import { useEffect, useState } from 'react';
import { LogOut, Menu, Shield } from 'lucide-react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import { useSession } from '@/features/identity';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@/shared/ui/sheet';

const NAV_ITEMS = [
  { to: '/panel', label: 'Özet', end: true },
  { to: '/panel/urunler', label: 'Ürün Yönetimi', end: false },
  { to: '/panel/kumaslar', label: 'Kumaş Yönetimi', end: false },
  { to: '/panel/teklifler', label: 'Teklif Talepleri', end: false },
  { to: '/panel/siparisler', label: 'Siparişler', end: false },
  { to: '/panel/kargo', label: 'Kargo', end: false },
] as const;

const NAV_LINK_CLASS =
  'flex items-center gap-3 rounded-lg px-3.5 py-2.5 text-[0.9375rem] font-medium transition-colors focus-visible:outline-none focus-visible:ring-3 focus-visible:ring-ring/50';

type WorkshopNavListProps = {
  isAdmin: boolean;
  onNavigate?: () => void;
  onLogout: () => void;
};

function WorkshopNavList({ isAdmin, onNavigate, onLogout }: WorkshopNavListProps) {
  return (
    <nav aria-label="Esra paneli menüsü" className="flex flex-1 flex-col justify-between gap-6">
      <ul className="space-y-2">
        {NAV_ITEMS.map(({ to, label, end }) => (
          <li key={to}>
            <NavLink
              to={to}
              end={end}
              onClick={onNavigate}
              className={({ isActive }) =>
                cn(
                  NAV_LINK_CLASS,
                  isActive
                    ? 'bg-primary text-primary-foreground'
                    : 'text-sidebar-foreground hover:bg-sidebar-accent hover:text-sidebar-accent-foreground',
                )
              }
            >
              {label}
            </NavLink>
          </li>
        ))}
        <li>
          <Link
            to="/"
            onClick={onNavigate}
            className={cn(
              NAV_LINK_CLASS,
              'text-sidebar-foreground hover:bg-sidebar-accent hover:text-sidebar-accent-foreground',
            )}
          >
            Mağazaya Dön
          </Link>
        </li>
      </ul>

      <div className="space-y-1 border-t border-sidebar-border pt-4">
        {isAdmin ? (
          <Link
            to="/admin"
            onClick={onNavigate}
            className={cn(
              NAV_LINK_CLASS,
              'text-sm text-sidebar-foreground hover:bg-sidebar-accent hover:text-sidebar-accent-foreground',
            )}
          >
            <Shield className="size-4 shrink-0" aria-hidden="true" />
            <span>Admin paneli</span>
          </Link>
        ) : null}
        <button
          type="button"
          onClick={onLogout}
          className={cn(
            NAV_LINK_CLASS,
            'w-full text-left text-sm text-destructive hover:bg-destructive/10',
          )}
        >
          <LogOut className="size-4 shrink-0" aria-hidden="true" />
          <span>Çıkış yap</span>
        </button>
      </div>
    </nav>
  );
}

export function WorkshopLayout() {
  const { user, logout } = useSession();
  const navigate = useNavigate();
  const location = useLocation();
  const [menuOpen, setMenuOpen] = useState(false);

  const isAdmin = Boolean(user?.roles.includes('Admin'));

  useEffect(() => {
    const titles: Record<string, string> = {
      '/panel': 'Özet · Esra paneli',
      '/panel/urunler': 'Ürün yönetimi · Esra paneli',
      '/panel/kumaslar': 'Kumaş yönetimi · Esra paneli',
      '/panel/teklifler': 'Teklifler · Esra paneli',
      '/panel/siparisler': 'Siparişler · Esra paneli',
      '/panel/kargo': 'Kargo ayarları · Esra paneli',
    };
    const title = titles[location.pathname];
    if (title) {
      document.title = title;
    }
  }, [location.pathname]);

  function handleLogout(): void {
    logout();
    void navigate('/', { replace: true });
  }

  return (
    <div className="flex min-h-svh flex-col bg-background text-foreground lg:flex-row lg:items-stretch">
      <header className="sticky top-0 z-30 border-b border-border bg-background lg:hidden">
        <div className="relative flex h-14 items-center px-4">
          <Sheet open={menuOpen} onOpenChange={setMenuOpen}>
            <SheetTrigger asChild>
              <Button type="button" variant="ghost" size="icon" aria-label="Menüyü aç">
                <Menu className="size-5" aria-hidden="true" />
              </Button>
            </SheetTrigger>
            <SheetContent side="left" className="flex w-64 flex-col bg-sidebar p-4">
              <SheetHeader className="px-0 pb-2 text-left">
                <SheetTitle className="font-heading text-xl text-primary">
                  Esra&apos;nın Paneli
                </SheetTitle>
                <SheetDescription>Atölye Yönetimi</SheetDescription>
              </SheetHeader>
              <WorkshopNavList
                isAdmin={isAdmin}
                onNavigate={() => setMenuOpen(false)}
                onLogout={handleLogout}
              />
            </SheetContent>
          </Sheet>

          <Link
            to="/panel"
            className="absolute left-1/2 -translate-x-1/2 font-heading text-lg font-semibold text-primary"
          >
            Esra&apos;nın Paneli
          </Link>
        </div>
      </header>

      <aside className="hidden w-56 shrink-0 flex-col gap-4 border-r border-sidebar-border bg-sidebar px-5 py-7 text-sidebar-foreground lg:flex">
        <div>
          <Link
            to="/panel"
            className="font-heading text-[1.375rem] font-semibold text-primary focus-visible:outline-2 focus-visible:outline-ring"
          >
            Esra&apos;nın Paneli
          </Link>
          <p className="mt-1 text-xs text-muted-foreground">
            Atölye Yönetimi{user ? ` · ${user.fullName}` : ''}
          </p>
        </div>
        <WorkshopNavList isAdmin={isAdmin} onLogout={handleLogout} />
      </aside>

      <main className="min-w-0 flex-1 p-4 sm:p-6 lg:px-5 lg:py-7">
        <Outlet />
      </main>
    </div>
  );
}
