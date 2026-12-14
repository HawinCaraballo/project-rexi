export const APP_NAME = "Rexi";

/** URL base de la API (.NET). Sin valor, las pantallas usan el almacén de la demo. */
export const API_URL = process.env.NEXT_PUBLIC_API_URL ?? "";

/** true mientras no exista backend: las pantallas leen y escriben en `lib/demo/store.ts`. */
export const USE_DEMO_DATA = API_URL === "";

export const DEFAULT_PAGE_SIZE = 20;
