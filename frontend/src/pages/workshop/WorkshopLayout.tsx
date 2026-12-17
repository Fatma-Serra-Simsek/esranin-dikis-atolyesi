import { useEffect, useState } from 'react';
import {
  FileText,
  LayoutDashboard,
  Menu,
  Package,
  Scissors,
  Shield,
  ShoppingBag,
} from 'lucide-react';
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
  { to: '/panel', label: 'Özet', icon: LayoutDashboard, end: true },
  { to: '/panel/urunler', label: 'Ürünler', icon: Package, end: false },
  { to: '/panel/kumaslar', label: 'Kumaşlar', icon: Scissors, end: false },
  { to: '/panel/teklifler', label: 'Teklifler', icon: FileText, end: false },
  { to: '/panel/siparisler', label: 'Siparişler', icon: ShoppingBag, end: false },
] as const;

type WorkshopNavListProps = {
  isAdmin: boolean;
  onNavigate?: () => void;
};

function WorkshopNavList({ isAdmin, onNavigate }: WorkshopNavListProps) {
  return (
    <nav aria-label="Esra paneli menüsü" className="flex flex-1 flex-col justify-between gap-6">
      <ul className="space-y-1">
        {NAV_ITEMS.map(({ to, label, icon: Icon, end }) => (
          <li key={to}>
            <NavLink
              to={to}
              end={end}
              onClick={onNavigate}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-3 rounded-md px-3 py-2 text-sm font-medium transition-colors',
                  isActive
                    ? 'bg-sidebar-accent text-sidebar-accent-foreground'
                    : 'text-sidebar-foreground/80 hover:bg-sidebar-accent/60 hover:text-sidebar-accent-foreground',
                )
              }
            >
              <Icon className="size-4 shrink-0" aria-hidden="true" />
              <span>{label}</span>
            </NavLink>
          </li>
        ))}
      </ul>

      {isAdmin ? (
        <div className="border-t border-sidebar-border pt-4">
          <Link
            to="/admin"
            onClick={onNavigate}
            className="flex items-center gap-3 rounded-md px-3 py-2 text-sm font-medium text-sidebar-foreground/80 transition-colors hover:bg-sidebar-accent/60 hover:text-sidebar-accent-foreground"
          >
            <Shield className="size-4 shrink-0" aria-hidden="true" />
            <span>Admin paneli</span>
          </Link>
        </div>
      ) : null}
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
    <div className="flex min-h-svh flex-col bg-background text-foreground">
      <header className="sticky top-0 z-30 border-b border-border bg-muted/40 backdrop-blur supports-[backdrop-filter]:bg-muted/60">
        <div className="flex h-14 items-center justify-between gap-4 px-4 sm:px-6">
          <div className="flex items-center gap-2 sm:gap-3">
            <Sheet open={menuOpen} onOpenChange={setMenuOpen}>
              <SheetTrigger asChild>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  className="lg:hidden"
                  aria-label="Menüyü aç"
                >
                  <Menu className="size-5" aria-hidden="true" />
                </Button>
              </SheetTrigger>
              <SheetContent side="left" className="flex w-64 flex-col bg-sidebar p-4">
                <SheetHeader className="px-0 pb-2 text-left">
                  <SheetTitle>Esra paneli</SheetTitle>
                  <SheetDescription>Atölye yönetim menüsü</SheetDescription>
                </SheetHeader>
                <WorkshopNavList isAdmin={isAdmin} onNavigate={() => setMenuOpen(false)} />
              </SheetContent>
            </Sheet>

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

      <div className="flex flex-1">
        <aside className="hidden w-60 shrink-0 flex-col border-r border-border bg-sidebar p-4 text-sidebar-foreground lg:flex">
          <WorkshopNavList isAdmin={isAdmin} />
        </aside>

        <main className="min-w-0 flex-1 p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
