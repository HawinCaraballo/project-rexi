import { apiClient } from "@/services/api";
import { guardarArchivo } from "@/lib/archivos";
import type {
  AnnouncementDetail,
  AnnouncementInput,
  AnnouncementRow,
  Audience,
  MyAnnouncement,
  Reach,
} from "../types";

function form(i: AnnouncementInput) {
  const f = new FormData();
  f.append("title", i.title);
  f.append("body", i.body);
  f.append("audience", i.kind);
  f.append("role", i.role);
  if (i.kind === "towers") i.towerIds.forEach((t) => f.append("towerIds", t));
  if (i.kind === "units") i.unitIds.forEach((u) => f.append("unitIds", u));
  if (i.importantUntil) f.append("importantUntil", i.importantUntil);
  if (i.publishAt) f.append("publishAt", i.publishAt);
  if (i.attachment) f.append("attachment", i.attachment);
  if (i.removeAttachment) f.append("removeAttachment", "true");
  return f;
}

const multipart = { headers: { "Content-Type": "multipart/form-data" } };

/** A6 Comunicados (administradora) y C5 Comunicados (residente). */
export const announcementService = {
  list: (complexId: string) =>
    apiClient
      .get<AnnouncementRow[]>(`/complexes/${complexId}/announcements`)
      .then((r) => r.data),
  get: (complexId: string, id: string) =>
    apiClient
      .get<AnnouncementDetail>(`/complexes/${complexId}/announcements/${id}`)
      .then((r) => r.data),
  reach: (complexId: string, audience: Audience) =>
    apiClient
      .post<Reach>(`/complexes/${complexId}/announcements/reach`, audience)
      .then((r) => r.data),
  create: (complexId: string, input: AnnouncementInput) =>
    apiClient
      .post<string>(
        `/complexes/${complexId}/announcements`,
        form(input),
        multipart,
      )
      .then((r) => r.data),
  update: (complexId: string, id: string, input: AnnouncementInput) =>
    apiClient
      .put(
        `/complexes/${complexId}/announcements/${id}`,
        form(input),
        multipart,
      )
      .then(() => undefined),
  withdraw: (complexId: string, id: string) =>
    apiClient
      .post(`/complexes/${complexId}/announcements/${id}/withdraw`)
      .then(() => undefined),
  cancelSchedule: (complexId: string, id: string) =>
    apiClient
      .post(`/complexes/${complexId}/announcements/${id}/cancel`)
      .then(() => undefined),
  attachment: (complexId: string, id: string, name: string) =>
    apiClient
      .get<Blob>(`/complexes/${complexId}/announcements/${id}/attachment`, {
        responseType: "blob",
      })
      .then((r) => guardarArchivo(r.data, name)),

  mine: () =>
    apiClient.get<MyAnnouncement[]>("/me/announcements").then((r) => r.data),
  /** Abrir el detalle cuenta como leído. */
  mineOne: (id: string) =>
    apiClient
      .get<MyAnnouncement>(`/me/announcements/${id}`)
      .then((r) => r.data),
  myAttachment: (id: string, name: string) =>
    apiClient
      .get<Blob>(`/me/announcements/${id}/attachment`, { responseType: "blob" })
      .then((r) => guardarArchivo(r.data, name)),
};
