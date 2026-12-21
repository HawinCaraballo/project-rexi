using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Finance;

/// <summary>
/// Cola en memoria del envío de recibos (CU-1.02.05): un trabajo por conjunto y mes, una cuota a la vez.
/// Cada cuota pasa a «enviada» solo cuando su recibo salió; si la API se reinicia a mitad, lo que falta sigue en
/// borrador y se puede volver a enviar sin duplicar. *Supuesto:* una sola instancia de la API; con varias, la cola
/// debe pasar a un almacén compartido.
/// </summary>
public sealed class ReceiptDispatcher : IReceiptDispatcher
{
    internal sealed class Job(Guid complexId, string period, IReadOnlyList<Guid> feeIds)
    {
        public Guid ComplexId { get; } = complexId;
        public string Period { get; } = period;
        public IReadOnlyList<Guid> FeeIds { get; } = feeIds;
        public int Sent;
        public volatile ReceiptDispatchStatus Status = ReceiptDispatchStatus.Sending;
        public readonly CancellationTokenSource Cancel = new();
        public ReceiptDispatchDto Snapshot() => new(Period, FeeIds.Count, Volatile.Read(ref Sent), Status);
    }

    private readonly ConcurrentDictionary<(Guid, string), Job> _jobs = new();
    private readonly Channel<Job> _queue = Channel.CreateUnbounded<Job>();

    internal ChannelReader<Job> Reader => _queue.Reader;

    public ReceiptDispatchDto Start(Guid complexId, string period, IReadOnlyList<Guid> feeIds)
    {
        var key = (complexId, period);
        while (true)
        {
            if (_jobs.TryGetValue(key, out var current))
            {
                if (current.Status == ReceiptDispatchStatus.Sending) return current.Snapshot();
                var fresh = new Job(complexId, period, feeIds);
                if (!_jobs.TryUpdate(key, fresh, current)) continue;
                _queue.Writer.TryWrite(fresh);
                return fresh.Snapshot();
            }
            var job = new Job(complexId, period, feeIds);
            if (!_jobs.TryAdd(key, job)) continue;
            _queue.Writer.TryWrite(job);
            return job.Snapshot();
        }
    }

    public ReceiptDispatchDto? Get(Guid complexId, string period) => _jobs.TryGetValue((complexId, period), out var j) ? j.Snapshot() : null;

    public ReceiptDispatchDto? Cancel(Guid complexId, string period)
    {
        if (!_jobs.TryGetValue((complexId, period), out var j)) return null;
        if (j.Status == ReceiptDispatchStatus.Sending)
        {
            j.Status = ReceiptDispatchStatus.Cancelled;
            j.Cancel.Cancel();
        }
        return j.Snapshot();
    }
}

/// <summary>Trabajador en segundo plano que vacía la cola de recibos.</summary>
public sealed class ReceiptDispatchWorker(ReceiptDispatcher dispatcher, IServiceScopeFactory scopes, TimeProvider clock, ILogger<ReceiptDispatchWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in dispatcher.Reader.ReadAllAsync(stoppingToken))
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, job.Cancel.Token);
            try
            {
                await RunAsync(job, linked.Token);
                if (job.Status == ReceiptDispatchStatus.Sending) job.Status = ReceiptDispatchStatus.Completed;
            }
            catch (OperationCanceledException) when (job.Cancel.IsCancellationRequested)
            {
                // Cancelado por la administradora: lo enviado se queda enviado.
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Lo que no alcanzó a salir sigue en borrador; el envío se puede repetir sin duplicar.
                logger.LogError(ex, "Falló el envío de recibos de {Period} del conjunto {ComplexId}", job.Period, job.ComplexId);
                job.Status = ReceiptDispatchStatus.Cancelled;
            }
        }
    }

    private async Task RunAsync(ReceiptDispatcher.Job job, CancellationToken ct)
    {
        foreach (var id in job.FeeIds)
        {
            ct.ThrowIfCancellationRequested();
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var sender = scope.ServiceProvider.GetRequiredService<IReceiptSender>();
            var fee = await db.Fees.FirstOrDefaultAsync(f => f.Id == id, ct);
            // Si entretanto se anuló o ya salió, no se envía otra vez.
            if (fee is null || fee.Status != FeeStatus.Draft) continue;
            await sender.SendAsync(fee, ct);
            fee.Status = FeeStatus.Sent;
            fee.SentAt = clock.GetUtcNow();
            // Las multas firmes que la cuota incluye pasan a «Cobrada» en la misma transacción (cada una se cobra una sola vez).
            foreach (var fine in await db.Fines.Where(f => f.FeeId == fee.Id && f.Status == Rexi.Domain.Fines.FineStatus.Final).ToListAsync(ct))
                if (fine.Charge(fee.SentAt.Value) is { } e) db.FineEvents.Add(e);
            // El canon de zonas comunes que la cuota incluye queda cobrado.
            foreach (var booking in await db.Bookings.Where(b => b.FeeId == fee.Id && b.ChargedAt == null).ToListAsync(ct))
                booking.ChargedAt = fee.SentAt;
            await db.SaveChangesAsync(CancellationToken.None);
            Interlocked.Increment(ref job.Sent);
        }
    }
}

/// <summary>
/// Recibo de desarrollo: deja constancia en el log. *Dato pendiente:* generar el PDF y enviar el aviso por la app
/// y por correo (proveedor de correo por definir; docs/architecture propone SendGrid).
/// </summary>
public sealed class LogReceiptSender(ILogger<LogReceiptSender> logger) : IReceiptSender
{
    public Task SendAsync(Fee fee, CancellationToken ct)
    {
        logger.LogInformation("Recibo de {Period} enviado a la unidad {UnitId} por {Total}", fee.Period, fee.UnitId, fee.Total);
        return Task.CompletedTask;
    }
}
