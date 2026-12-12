import { FileQuestion } from 'lucide-react';
import { Link } from 'react-router';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';

export function NotFoundPage() {
  return (
    <div className="mx-auto max-w-2xl py-8">
      <EmptyState
        title="Sayfa bulunamadı"
        description="Aradığınız sayfa kaldırılmış, adı değişmiş ya da geçici olarak kullanılamıyor olabilir."
        icon={<FileQuestion className="size-6" aria-hidden="true" />}
        action={
          <Button asChild>
            <Link to="/">Ana sayfaya dön</Link>
          </Button>
        }
      />
    </div>
  );
}
