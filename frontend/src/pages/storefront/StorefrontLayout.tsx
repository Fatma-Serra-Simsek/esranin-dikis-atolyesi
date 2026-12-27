import { useRef, useState } from 'react';
import { ChevronDown, LogOut, Menu, Shield, Store, User } from 'lucide-react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router';
import { AssistantChat } from '@/features/assistant';
import { CartButton, MiniCart } from '@/features/cart';
import { useSession } from '@/features/identity';
import { MeasurementGuideDialog } from '@/features/measurement';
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
  { to: '/', label: 'Ana Sayfa', end: true },
  { to: '/urunler', label: 'Ürünler', end: false },
  { to: '/kumaslar', label: 'Kumaşlar', end: false },
  { to: '/ozel-dikim', label: 'Özel Dikim', end: false },
] as const;

const FOOTER_LINKS = [
  { to: '/urunler', label: 'Ürünler' },
  { to: '/kumaslar', label: 'Kumaşlar' },
  { to: '/ozel-dikim', label: 'Özel Dikim' },
] as const;

const MOBILE_LINK_CLASS =
  'rounded-lg px-3 py-2 text-sm font-medium transition-colors hover:bg-secondary focus-visible:outline-2 focus-visible:outline-ring';

const DESKTOP_LINK_CLASS =
  'rounded-sm px-1 py-2 text-xs font-medium tracking-[0.02em] whitespace-nowrap uppercase lg:text-[0.8125rem] lg:tracking-[0.06em] xl:px-2 xl:tracking-[0.12em] transition-colors hover:text-primary focus-visible:outline-2 focus-visible:outline-ring';

const CURRENT_YEAR = new Date().getFullYear();

export function StorefrontLayout() {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [guideOpen, setGuideOpen] = useState(false);
  const menuButtonRef = useRef<HTMLButtonElement>(null);
  const guideButtonRef = useRef<HTMLButtonElement>(null);
  /** Rehber kapanınca odağın döneceği düğme (masaüstü bağlantısı ya da mobil menü düğmesi). */
  const guideReturnRef = useRef<HTMLButtonElement>(null);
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
    <div className="flex min-h-svh flex-col overflow-x-clip bg-background text-foreground">
      <p className="bg-foreground px-4 py-2 text-center text-xs text-background sm:text-[0.8125rem]">
        Özel dikim taleplerinize 24 saat içinde teklif vermeyi hedefliyoruz
      </p>
      <header className="sticky top-0 z-40 border-b border-border bg-background/95 backdrop-blur supports-backdrop-filter:bg-background/80">
        <div className="relative mx-auto flex h-14 max-w-7xl items-center justify-between gap-4 px-4 sm:px-6 md:h-[4.5rem] lg:px-8">
          <div className="flex min-w-0 items-center gap-2">
            <Sheet open={mobileMenuOpen} onOpenChange={setMobileMenuOpen}>
              <SheetTrigger asChild>
                <Button
                  ref={menuButtonRef}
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
                      end={item.end}
                      onClick={() => setMobileMenuOpen(false)}
                      className={({ isActive }) =>
                        cn(
                          MOBILE_LINK_CLASS,
                          isActive ? 'bg-secondary text-primary' : 'text-foreground',
                        )
                      }
                    >
                      {item.label}
                    </NavLink>
                  ))}
                  <button
                    type="button"
                    aria-haspopup="dialog"
                    onClick={() => {
                      guideReturnRef.current = menuButtonRef.current;
                      setMobileMenuOpen(false);
                      setGuideOpen(true);
                    }}
                    className={cn(MOBILE_LINK_CLASS, 'text-left text-foreground')}
                  >
                    Ölçü Rehberi
                  </button>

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
                            MOBILE_LINK_CLASS,
                            isActive ? 'bg-secondary text-primary' : 'text-foreground',
                          )
                        }
                      >
                        Siparişlerim
                      </NavLink>

                      {canAccessWorkshop ? (
                        <Link
                          to="/panel"
                          onClick={() => setMobileMenuOpen(false)}
                          className={cn(MOBILE_LINK_CLASS, 'text-foreground')}
                        >
                          Esra paneli
                        </Link>
                      ) : null}

                      {canAccessAdmin ? (
                        <Link
                          to="/admin"
                          onClick={() => setMobileMenuOpen(false)}
                          className={cn(MOBILE_LINK_CLASS, 'text-foreground')}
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
                        className={cn(MOBILE_LINK_CLASS, 'text-primary')}
                      >
                        Giriş yap
                      </Link>
                      <Link
                        to="/kayit"
                        onClick={() => setMobileMenuOpen(false)}
                        className={cn(MOBILE_LINK_CLASS, 'text-foreground')}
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
              className="absolute left-1/2 shrink-0 -translate-x-1/2 rounded-md focus-visible:outline-2 focus-visible:outline-ring md:static md:translate-x-0"
            >
              <img
                src="/logo.webp"
                alt="Esra'nın Dikiş Atölyesi"
                width={160}
                height={160}
                className="size-11 mix-blend-multiply md:size-14"
              />
            </Link>
          </div>

          <nav
            aria-label="Ana menü"
            className="hidden items-center gap-1 md:flex lg:gap-2 xl:gap-8"
          >
            {NAV_ITEMS.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.end}
                className={({ isActive }) =>
                  cn(DESKTOP_LINK_CLASS, isActive ? 'text-primary' : 'text-foreground')
                }
              >
                {item.label}
              </NavLink>
            ))}
            <button
              ref={guideButtonRef}
              type="button"
              aria-haspopup="dialog"
              onClick={() => {
                guideReturnRef.current = guideButtonRef.current;
                setGuideOpen(true);
              }}
              className={cn(DESKTOP_LINK_CLASS, 'text-foreground')}
            >
              Ölçü Rehberi
            </button>
          </nav>

          <div className="flex shrink-0 items-center gap-2">
            {isAuthenticated ? (
              <NavLink
                to="/siparislerim"
                className={({ isActive }) =>
                  cn(
                    'hidden rounded-lg px-3 py-2 text-sm font-medium transition-colors hover:text-primary focus-visible:outline-2 focus-visible:outline-ring lg:inline-flex',
                    isActive ? 'text-primary' : 'text-foreground',
                  )
                }
              >
                Siparişlerim
              </NavLink>
            ) : null}

            {isAuthenticated && user ? (
              <DropdownMenu>
                <DropdownMenuTrigger asChild>
                  <Button variant="ghost" className="hidden gap-1.5 md:inline-flex">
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
              <Button asChild className="hidden md:order-last md:inline-flex">
                <Link to="/giris">Giriş Yap</Link>
              </Button>
            )}

            <CartButton />
          </div>
        </div>
      </header>

      <MiniCart />
      <MeasurementGuideDialog
        open={guideOpen}
        onOpenChange={setGuideOpen}
        returnFocusRef={guideReturnRef}
      />
      <AssistantChat />

      <main className="mx-auto w-full max-w-7xl flex-1 px-4 py-4 sm:px-6 md:py-7 lg:px-8">
        <Outlet />
      </main>

      <footer className="mx-4 mb-4 rounded-xl bg-foreground text-background md:mx-0 md:mb-0 md:mt-8 md:rounded-none">
        <div className="mx-auto flex max-w-7xl flex-col gap-2 px-4 py-4 sm:px-6 md:flex-row md:items-center md:justify-between md:py-10 lg:px-8">
          <p className="font-heading text-base font-semibold">
            Esra&apos;nın Dikiş Atölyesi
            <span className="hidden md:inline"> · Hazır Ürün &amp; Kişiye Özel Dikim</span>
          </p>
          <nav aria-label="Alt menü" className="flex flex-wrap items-center gap-x-1.5 text-xs">
            {FOOTER_LINKS.map((item) => (
              <span key={item.to} className="flex items-center gap-1.5">
                <Link
                  to={item.to}
                  className="underline-offset-4 hover:underline focus-visible:rounded-sm focus-visible:outline-2 focus-visible:outline-ring"
                >
                  {item.label}
                </Link>
                <span aria-hidden="true">·</span>
              </span>
            ))}
            <span>© {CURRENT_YEAR}</span>
          </nav>
        </div>
      </footer>
    </div>
  );
}
