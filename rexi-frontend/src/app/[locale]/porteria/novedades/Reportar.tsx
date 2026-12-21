"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Button } from "@/components/ui/Button";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { ReportarNovedad } from "@/modules/incidents/components/ReportarNovedad";

/** Portería reporta una novedad durante su turno (openspec/changes/reportes-novedades-ia). */
export function Reportar() {
  const t = useTranslations("novedades");
  useRequireSession();
  const [abierto, setAbierto] = useState(false);
  const [aviso, setAviso] = useState("");
  return (
    <>
      {aviso && <p role="status" className="type-body">{aviso}</p>}
      <div>
        <Button onClick={() => { setAviso(""); setAbierto(true); }}>{t("mine.new")}</Button>
      </div>
      {abierto && <ReportarNovedad from="gate" onClose={() => setAbierto(false)} onSent={() => setAviso(t("gate.sent"))} />}
    </>
  );
}
