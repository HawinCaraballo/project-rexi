/** Encuestas (openspec/changes/encuestas-votaciones). Espejo de rexi-backend › Rexi.Application/Surveys. Consultivas, no vinculantes. */
export type SurveyStatus = "open" | "closed" | "cancelled";

export interface SurveyRow {
  id: string;
  question: string;
  status: SurveyStatus;
  closesAt: string;
  audience: string;
  votes: number;
  eligible: number;
  createdAt: string;
}

export interface OptionResult {
  id: string;
  text: string;
  votes: number;
  percent: number;
}

/** Resultados agregados: nunca dicen cuál unidad votó cuál. */
export interface SurveyDetail {
  id: string;
  question: string;
  status: SurveyStatus;
  closesAt: string;
  closedAt: string | null;
  audience: string;
  cancelReason: string | null;
  options: OptionResult[];
  votes: number;
  eligible: number;
  participation: number;
}

export interface NewSurvey {
  question: string;
  options: string[];
  /** 0 = todo el conjunto, 1 = torres. */
  audience: 0 | 1;
  towerIds: string[];
  closesAt: string;
}

export interface MySurvey {
  id: string;
  question: string;
  status: SurveyStatus;
  closesAt: string;
  canVote: boolean;
  cancelReason: string | null;
  /** `votes` y `percent` solo llegan cuando la encuesta cerró. */
  options: { id: string; text: string; votes: number | null; percent: number | null }[];
  units: { unitId: string; unit: string; votedOptionId: string | null }[];
  participation: number | null;
}
