"use client";

import { useState } from "react";
import { Select } from "@/components/ui/Field";

/** Propietario con varias unidades: una sola cuenta y un selector (F6). */
export function SelectorUnidad({ actual, otras }: { actual: string; otras: string[] }) {
  const [u, setU] = useState(actual);
  return (
    <Select label="Unidad" value={u} onChange={(e) => setU(e.target.value)} className="tablet:w-filter">
      {[actual, ...otras].map((x) => (
        <option key={x} value={x}>
          {x}
        </option>
      ))}
    </Select>
  );
}
