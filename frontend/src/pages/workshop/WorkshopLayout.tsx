import { Link, Outlet, useNavigate } from 'react-router';
import { useSession } from '@/features/identity';
import { Button } from '@/shared/ui/button';

export function WorkshopLayout() {
  const { user, logout } = useSession();
  const navigate = useNavigate();

  function handleLogout(): void {
    logout();
    void navigate('/', { replace: true });
  }

  return (
    <div className="flex min-h-svh flex-col bg-background text-foreground">
      <header className="border-b border-border bg-muted/40">
        <div className="flex h-14 items-center justify-between gap-4 px-4 sm:px-6">
          <div className="flex items-center gap-3">
            <Link to="/panel" className="text-base font-semibold tracking-tight text-foreground">
              Esra paneli
            </Link>
            {user ? (
              <span className="hidden text-xs text-muted-foreground sm:inline">
                ({user.fullName})
              </span>
            ) : null}
          </div>

          <div className="flex items-center gap-2">
            <Button variant="ghost" size="sm" asChild>
              <Link to="/">Mağazaya dön</Link>
            </Button>
            <Button type="button" variant="outline" size="sm" onClick={handleLogout}>
              Çıkış yap
            </Button>
          </div>
        </div>
      </header>

      <div className="flex flex-1 flex-col md:flex-row">
        <aside
          aria-label="Esra paneli menüsü"
          className="border-b border-border bg-sidebar p-4 text-sidebar-foreground md:w-60 md:shrink-0 md:border-r md:border-b-0"
        >
          <p className="text-xs text-muted-foreground">Menü öğeleri yakında eklenecek.</p>
        </aside>

        <main className="flex-1 p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
