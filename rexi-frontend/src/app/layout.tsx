import type { Metadata } from "next";
import { Inter, Manrope } from "next/font/google";
import "./globals.css";
import { Providers } from "./providers";

const inter = Inter({
  variable: "--font-inter",
  subsets: ["latin"],
  display: "swap",
});

const manrope = Manrope({
  variable: "--font-manrope",
  subsets: ["latin"],
  display: "swap",
});

export const metadata: Metadata = {
  title: "Rexi",
  description: "Rexi: administración de propiedad horizontal",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="es" className={`${inter.variable} ${manrope.variable} h-full antialiased`} suppressHydrationWarning>
      <head>
        {/* Antes de pintar: el modo presentación viene encendido salvo que se haya apagado en este navegador. */}
        <script dangerouslySetInnerHTML={{ __html: `try{if(localStorage.getItem("rexi-presentacion")!=="0")document.documentElement.dataset.presentacion=""}catch(e){}` }} />
      </head>
      <body className="min-h-full">
        <Providers>{children}</Providers>
      </body>
    </html>
  );
}
