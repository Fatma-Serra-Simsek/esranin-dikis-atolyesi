import { Link } from 'react-router';
import { Button } from '@/shared/ui/button';

export function HomePage() {
  return (
    <section className="flex flex-col items-center justify-center gap-6 py-16 text-center">
      <h1 className="text-3xl font-semibold tracking-tight">Esra&apos;nın Dikiş Atölyesi</h1>
      <Button asChild>
        <Link to="/urunler">Başlayalım</Link>
      </Button>
    </section>
  );
}
