import { apiClient } from "@/services/api";
import type { Complex, ComplexInput, ComplexListItem, CreateUnitInput, Structure, Unit, UnitInput } from "../types";

/** Estructura del conjunto (E01). Endpoints de rexi-backend › ComplexesController. */
export const residentialService = {
  listComplexes: () => apiClient.get<ComplexListItem[]>("/complexes").then((r) => r.data),
  getComplex: (id: string) => apiClient.get<Complex>(`/complexes/${id}`).then((r) => r.data),
  createComplex: (body: ComplexInput) => apiClient.post<Complex>("/complexes", body).then((r) => r.data),
  updateComplex: (id: string, body: ComplexInput) => apiClient.put<Complex>(`/complexes/${id}`, body).then((r) => r.data),
  getStructure: (id: string, params: { towerId?: string; page: number; pageSize: number }) =>
    apiClient.get<Structure>(`/complexes/${id}/structure`, { params }).then((r) => r.data),
  getUnit: (id: string) => apiClient.get<Unit>(`/units/${id}`).then((r) => r.data),
  createUnit: (complexId: string, body: CreateUnitInput) => apiClient.post<Unit>(`/complexes/${complexId}/units`, body).then((r) => r.data),
  updateUnit: (id: string, body: UnitInput) => apiClient.put<Unit>(`/units/${id}`, body).then((r) => r.data),
};
