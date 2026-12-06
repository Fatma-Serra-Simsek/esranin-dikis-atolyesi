import { useState } from 'react';
import { Button } from '@/shared/ui/button';

export function HomePage() {
  // CI denemesi: kasitli lint hatasi (kosullu hook cagrisi)
  if (Math.random() > 1) {
    useState(0);
  }

  return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-6 p-6">
      <h1 className="text-3xl font-semibold tracking-tight">Esra&apos;nın Dikiş Atölyesi</h1>
      <Button>Başlayalım</Button>
    </main>
  );
}
