import { Clock } from 'lucide-react';
import { Link } from 'react-router';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';

type ComingSoonPageProps = {
  title: string;
  description?: string;
};

export function ComingSoonPage({
  title,
  description = 'Bu sayfa çok yakında hizmete açılacak.',
}: ComingSoonPageProps) {
  return (
    <div className="mx-auto max-w-2xl py-8">
      <EmptyState
        title={title}
        description={description}
        icon={<Clock className="size-6" aria-hidden="true" />}
        action={
          <Button asChild>
            <Link to="/">Ana sayfaya dön</Link>
          </Button>
        }
      />
    </div>
  );
}
