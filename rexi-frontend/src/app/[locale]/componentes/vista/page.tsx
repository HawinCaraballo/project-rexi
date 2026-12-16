import { getPathname } from "@/i18n/navigation";
import type { Locale } from "@/i18n/routing";

export const metadata = { title: "Vista por pantalla | Rexi" };

const frames = [
  { name: "Celular", width: 390, height: 844, scale: 0.6 },
  { name: "Tablet", width: 768, height: 1024, scale: 0.5 },
  { name: "Escritorio", width: 1280, height: 900, scale: 0.5 },
];

/** Los mismos componentes en tres anchos a la vez (390, 768 y 1280 px), en el idioma de la página. */
export default async function Vista({ params }: { params: Promise<{ locale: string }> }) {
  const { locale } = await params;
  const catalogo = getPathname({ href: "/componentes", locale: locale as Locale });
  return (
    <main className="flex flex-col gap-6 px-page py-8">
      <h1 className="type-title-2">Vista por tamaño de pantalla</h1>
      <div className="flex gap-8 overflow-x-auto pb-4" tabIndex={0} role="region" aria-label="Vista en celular, tablet y escritorio">
        {frames.map((f) => (
          <figure key={f.name} className="flex shrink-0 flex-col gap-2">
            <figcaption className="type-label">
              {f.name} <span className="text-text-tertiary">{f.width} px</span>
            </figcaption>
            <div className="overflow-hidden rounded-lg border-2 border-divider bg-surface" style={{ width: f.width * f.scale, height: f.height * f.scale }}>
              <iframe
                title={`${f.name}, ${f.width} px`}
                src={catalogo}
                style={{ width: f.width, height: f.height, transform: `scale(${f.scale})`, transformOrigin: "0 0", border: 0 }}
              />
            </div>
          </figure>
        ))}
      </div>
    </main>
  );
}
