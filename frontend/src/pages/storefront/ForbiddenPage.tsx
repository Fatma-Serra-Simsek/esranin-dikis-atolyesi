import { ShieldAlert } from 'lucide-react';
import { Link } from 'react-router';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';

export function ForbiddenPage() {
  return (
    <div className="mx-auto flex min-h-[60svh] max-w-2xl items-center justify-center px-4 py-8">
      <EmptyState
        className="w-full"
        title="Bu sayfaya erişim yetkiniz yok"
        description="Bu alanı görüntülemek için gerekli yetkiye sahip değilsiniz."
        icon={<ShieldAlert className="size-6 text-destructive" aria-hidden="true" />}
        action={
          <Button asChild>
            <Link to="/">Ana sayfaya dön</Link>
          </Button>
        }
      />
    </div>
  );
}
