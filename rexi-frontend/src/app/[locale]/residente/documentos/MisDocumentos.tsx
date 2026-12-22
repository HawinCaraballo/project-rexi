"use client";

import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { fechaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useMyDocuments } from "@/modules/documents/hooks/useDocuments";
import { myDocumentService } from "@/modules/documents/services/documentService";
import type { MyDocument } from "@/modules/documents/types";

/** Biblioteca del residente (openspec/changes/chatbot-reglamento): los documentos vigentes de su conjunto. */
export function MisDocumentos() {
  const t = useTranslations("documentos");
  const listo = useRequireSession();
  const q = useMyDocuments(listo);

  const columnas: Column<MyDocument>[] = [
    { key: "titulo", header: t("cols.title"), mobile: "title", emphasis: true, render: (r) => r.title },
    { key: "tipo", header: t("cols.kind"), render: (r) => t(`kind.${r.kind}`) },
    { key: "version", header: t("cols.version"), mobile: "status", render: (r) => r.version },
    { key: "vigencia", header: t("cols.effective"), render: (r) => fechaCorta(r.effectiveFrom) },
  ];

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );

  return (
    <>
      <div>
        <ButtonLink href="/residente/asistente">{t("mine.ask")}</ButtonLink>
      </div>
      <DataTable
        caption={t("mine.title")}
        columns={columnas}
        rows={q.data ?? []}
        rowKey={(r) => r.id}
        loading={!q.data}
        actions={(r) => (
          <Button size="sm" variant="secondary" onClick={() => void myDocumentService.open(r.id)}>
            {t("download")} <span className="sr-only">{r.title}</span>
          </Button>
        )}
        empty={<EmptyState title={t("mine.emptyTitle")} description={t("mine.emptyDescription")} />}
      />
    </>
  );
}
