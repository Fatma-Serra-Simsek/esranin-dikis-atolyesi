import { useState } from 'react';
import { ChevronDown, LogOut, Menu, Shield, ShoppingBag, Store, User } from 'lucide-react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router';
import { useSession } from '@/features/identity';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/shared/ui/dropdown-menu';
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@/shared/ui/sheet';

const NAV_ITEMS = [
  { to: '/urunler', label: 'Ürünler' },
  { to: '/kumaslar', label: 'Kumaşlar' },
  { to: '/ozel-dikim', label: 'Özel Dikim' },
] as const;

const CART_ITEM_COUNT = 0;
const CURRENT_YEAR = new Date().getFullYear();

export function StorefrontLayout() {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const { user, isAuthenticated, hasRole, hasAnyRole, logout } = useSession();
  const navigate = useNavigate();

  const canAccessWorkshop = hasAnyRole(['Workshop', 'Admin']);
  const canAccessAdmin = hasRole('Admin');

  function handleLogout(): void {
    logout();
    setMobileMenuOpen(false);
    void navigate('/', { replace: true });
  }

  return (
    <div className="flex min-h-svh flex-col bg-background text-foreground">
      <header className="sticky top-0 z-40 border-b border-border bg-background/95 backdrop-blur supports-backdrop-filter:bg-background/80">
        <div className="mx-auto flex h-16 max-w-6xl items-center justify-between gap-4 px-4 sm:px-6">
          <div className="flex min-w-0 items-center gap-2">
            <Sheet open={mobileMenuOpen} onOpenChange={setMobileMenuOpen}>
              <SheetTrigger asChild>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  className="md:hidden"
                  aria-label="Menüyü aç"
                >
                  <Menu className="size-5" aria-hidden="true" />
                </Button>
              </SheetTrigger>
              <SheetContent side="left" className="w-72">
                <SheetHeader>
                  <SheetTitle>Esra&apos;nın Dikiş Atölyesi</SheetTitle>
                  <SheetDescription>Gezinme menüsü</SheetDescription>
                </SheetHeader>
                <nav aria-label="Mobil menü" className="flex flex-col gap-1 px-4">
                  {NAV_ITEMS.map((item) => (
                    <NavLink
                      key={item.to}
                      to={item.to}
                      onClick={() => setMobileMenuOpen(false)}
                      className={({ isActive }) =>
                        cn(
                          'rounded-lg px-3 py-2 text-sm font-medium transition-colors hover:bg-muted focus-visible:outline-2 focus-visible:outline-ring',
                          isActive ? 'bg-muted text-foreground' : 'text-muted-foreground',
                        )
                      }
                    >
                      {item.label}
                    </NavLink>
                  ))}

                  <div className="my-2 border-t border-border" />

                  {isAuthenticated && user ? (
                    <>
                      <div className="px-3 py-1.5">
                        <p className="truncate text-sm font-medium text-foreground">
                          {user.fullName}
                        </p>
                        <p className="truncate text-xs text-muted-foreground">{user.email}</p>
                      </div>

                      <NavLink
                        to="/siparislerim"
                        onClick={() => setMobileMenuOpen(false)}
                        className={({ isActive }) =>
                          cn(
                            'rounded-lg px-3 py-2 text-sm font-medium transition-colors hover:bg-muted focus-visible:outline-2 focus-visible:outline-ring',
                            isActive ? 'bg-muted text-foreground' : 'text-muted-foreground',
                          )
                        }
                      >
                        Siparişlerim
                      </NavLink>

                      {canAccessWorkshop ? (
                        <Link
                          to="/panel"
                          onClick={() => setMobileMenuOpen(false)}
                          className="rounded-lg px-3 py-2 text-sm font-medium text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
                        >
                          Esra paneli
                        </Link>
                      ) : null}

                      {canAccessAdmin ? (
                        <Link
                          to="/admin"
                          onClick={() => setMobileMenuOpen(false)}
                          className="rounded-lg px-3 py-2 text-sm font-medium text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
                        >
                          Admin paneli
                        </Link>
                      ) : null}

                      <button
                        type="button"
                        onClick={handleLogout}
                        className="mt-1 flex items-center gap-2 rounded-lg px-3 py-2 text-left text-sm font-medium text-destructive transition-colors hover:bg-destructive/10 focus-visible:outline-2 focus-visible:outline-ring"
                      >
                        <LogOut className="size-4" aria-hidden="true" />
                        Çıkış yap
                      </button>
                    </>
                  ) : (
                    <>
                      <Link
                        to="/giris"
                        onClick={() => setMobileMenuOpen(false)}
                        className="rounded-lg px-3 py-2 text-sm font-medium text-foreground transition-colors hover:bg-muted focus-visible:outline-2 focus-visible:outline-ring"
                      >
                        Giriş yap
                      </Link>
                      <Link
                        to="/kayit"
                        onClick={() => setMobileMenuOpen(false)}
                        className="rounded-lg px-3 py-2 text-sm font-medium text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
                      >
                        Kayıt ol
                      </Link>
                    </>
                  )}
                </nav>
              </SheetContent>
            </Sheet>

            <Link
              to="/"
              className="truncate text-base font-semibold tracking-tight text-foreground transition-colors hover:text-primary/80 focus-visible:rounded-md focus-visible:outline-2 focus-visible:outline-ring sm:text-lg"
            >
              Esra&apos;nın Dikiş Atölyesi
            </Link>
          </div>

          <nav aria-label="Ana menü" className="hidden items-center gap-1 md:flex">
            {NAV_ITEMS.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) =>
                  cn(
                    'rounded-lg px-3 py-2 text-sm font-medium transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring',
                    isActive ? 'bg-muted text-foreground' : 'text-muted-foreground',
                  )
                }
              >
                {item.label}
              </NavLink>
            ))}
          </nav>

          <div className="flex shrink-0 items-center gap-2">
            {isAuthenticated ? (
              <NavLink
                to="/siparislerim"
                className={({ isActive }) =>
                  cn(
                    'hidden rounded-lg px-3 py-2 text-sm font-medium transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring md:inline-flex',
                    isActive ? 'bg-muted text-foreground' : 'text-muted-foreground',
                  )
                }
              >
                Siparişlerim
              </NavLink>
            ) : null}

            {isAuthenticated && user ? (
              <DropdownMenu>
                <DropdownMenuTrigger asChild>
                  <Button variant="ghost" size="sm" className="hidden gap-1.5 md:inline-flex">
                    <User className="size-4" aria-hidden="true" />
                    <span>Hesabım</span>
                    <ChevronDown className="size-3.5 text-muted-foreground" aria-hidden="true" />
                  </Button>
                </DropdownMenuTrigger>
                <DropdownMenuContent align="end" className="w-56">
                  <DropdownMenuLabel className="font-normal">
                    <div className="flex flex-col space-y-0.5">
                      <p className="truncate text-sm font-medium text-foreground">
                        {user.fullName}
                      </p>
                      <p className="truncate text-xs text-muted-foreground">{user.email}</p>
                    </div>
                  </DropdownMenuLabel>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem asChild>
                    <Link to="/siparislerim">Siparişlerim</Link>
                  </DropdownMenuItem>
                  {canAccessWorkshop ? (
                    <DropdownMenuItem asChild>
                      <Link to="/panel">
                        <Store className="size-4" aria-hidden="true" />
                        Esra paneli
                      </Link>
                    </DropdownMenuItem>
                  ) : null}
                  {canAccessAdmin ? (
                    <DropdownMenuItem asChild>
                      <Link to="/admin">
                        <Shield className="size-4" aria-hidden="true" />
                        Admin paneli
                      </Link>
                    </DropdownMenuItem>
                  ) : null}
                  <DropdownMenuSeparator />
                  <DropdownMenuItem variant="destructive" onSelect={handleLogout}>
                    <LogOut className="size-4" aria-hidden="true" />
                    Çıkış yap
                  </DropdownMenuItem>
                </DropdownMenuContent>
              </DropdownMenu>
            ) : (
              <Button variant="ghost" size="sm" asChild className="hidden md:inline-flex">
                <Link to="/giris">Giriş yap</Link>
              </Button>
            )}

            <Button
              variant="outline"
              size="sm"
              asChild
              aria-label={`Sepet, ${CART_ITEM_COUNT} ürün`}
            >
              <Link to="/sepet" className="gap-1.5">
                <ShoppingBag className="size-4" aria-hidden="true" />
                <span className="hidden sm:inline">Sepet</span>
                <span className="inline-flex min-w-5 items-center justify-center rounded-full bg-primary px-1.5 py-0.5 text-xs font-medium text-primary-foreground">
                  {CART_ITEM_COUNT}
                </span>
              </Link>
            </Button>
          </div>
        </div>
      </header>

      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-8 sm:px-6">
        <Outlet />
      </main>

      <footer className="border-t border-border bg-muted/40">
        <div className="mx-auto grid max-w-6xl gap-8 px-4 py-10 sm:grid-cols-2 sm:px-6 lg:grid-cols-3">
          <div className="space-y-2">
            <p className="text-base font-semibold text-foreground">Esra&apos;nın Dikiş Atölyesi</p>
            <p className="text-sm text-muted-foreground">
              Özenle seçilmiş kumaşlar, hazır koleksiyonlar ve size özel dikim hizmetleri.
            </p>
          </div>

          <div className="space-y-2">
            <p className="text-sm font-semibold text-foreground">İletişim</p>
            <address className="space-y-1 text-sm not-italic text-muted-foreground">
              <p>Atölye Adresi: Örnek Mah. Dikiş Sok. No: 12, İstanbul</p>
              <p>
                E-posta:{' '}
                <a
                  href="mailto:iletisim@ornek.test"
                  className="underline-offset-4 hover:text-foreground hover:underline"
                >
                  iletisim@ornek.test
                </a>
              </p>
              <p>Telefon: +90 5XX XXX XX XX</p>
            </address>
          </div>

          <div className="space-y-2">
            <p className="text-sm font-semibold text-foreground">Sosyal Medya</p>
            <ul className="flex flex-wrap gap-4 text-sm text-muted-foreground">
              <li>
                <a
                  href="https://instagram.com"
                  target="_blank"
                  rel="noreferrer"
                  className="underline-offset-4 hover:text-foreground hover:underline focus-visible:rounded-sm focus-visible:outline-2 focus-visible:outline-ring"
                >
                  Instagram
                </a>
              </li>
              <li>
                <a
                  href="https://pinterest.com"
                  target="_blank"
                  rel="noreferrer"
                  className="underline-offset-4 hover:text-foreground hover:underline focus-visible:rounded-sm focus-visible:outline-2 focus-visible:outline-ring"
                >
                  Pinterest
                </a>
              </li>
            </ul>
          </div>
        </div>

        <div className="border-t border-border">
          <div className="mx-auto max-w-6xl px-4 py-4 text-center text-xs text-muted-foreground sm:px-6">
            © {CURRENT_YEAR} Esra&apos;nın Dikiş Atölyesi. Tüm hakları saklıdır.
          </div>
        </div>
      </footer>
    </div>
  );
}
