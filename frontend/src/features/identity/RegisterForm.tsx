import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { toast } from 'sonner';
import { useRegister } from '@/shared/api/generated/identity/identity';
import { Button } from '@/shared/ui/button';
import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';
import { handleIdentityApiError } from './formErrors';
import { sanitizeReturnPath } from './redirect';
import { registerSchema, type RegisterFormValues } from './schemas';
import { useSession } from './useSession';

export function RegisterForm() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { setSession } = useSession();
  const registerMutation = useRegister();

  const returnParam = searchParams.get('donus');
  const redirectTarget = sanitizeReturnPath(returnParam);
  const loginLink = returnParam ? `/giris?donus=${encodeURIComponent(returnParam)}` : '/giris';

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      fullName: '',
      email: '',
      phone: '',
      password: '',
      confirmPassword: '',
    },
  });

  const onSubmit = handleSubmit((values) => {
    const trimmedPhone = values.phone?.trim();
    registerMutation.mutate(
      {
        data: {
          fullName: values.fullName,
          email: values.email,
          password: values.password,
          ...(trimmedPhone ? { phone: trimmedPhone } : {}),
        },
      },
      {
        onSuccess: (authResponse) => {
          setSession(authResponse);
          toast.success('Hesabınız oluşturuldu ve giriş yapıldı.');
          void navigate(redirectTarget, { replace: true });
        },
        onError: (error) => {
          handleIdentityApiError(error, setError, ['fullName', 'email', 'phone', 'password']);
        },
      },
    );
  });

  return (
    <form onSubmit={onSubmit} noValidate className="space-y-4">
      <div className="space-y-1.5">
        <Label htmlFor="register-fullName">Ad soyad</Label>
        <Input
          id="register-fullName"
          type="text"
          autoComplete="name"
          placeholder="Adınız Soyadınız"
          aria-invalid={Boolean(errors.fullName)}
          aria-describedby={errors.fullName ? 'register-fullName-error' : undefined}
          {...register('fullName')}
        />
        {errors.fullName ? (
          <p id="register-fullName-error" role="alert" className="text-xs text-destructive">
            {errors.fullName.message}
          </p>
        ) : null}
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="register-email">E-posta</Label>
        <Input
          id="register-email"
          type="email"
          autoComplete="email"
          placeholder="ornek@eposta.com"
          aria-invalid={Boolean(errors.email)}
          aria-describedby={errors.email ? 'register-email-error' : undefined}
          {...register('email')}
        />
        {errors.email ? (
          <p id="register-email-error" role="alert" className="text-xs text-destructive">
            {errors.email.message}
          </p>
        ) : null}
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="register-phone">Telefon (isteğe bağlı)</Label>
        <Input
          id="register-phone"
          type="tel"
          autoComplete="tel"
          placeholder="05XX XXX XX XX"
          aria-invalid={Boolean(errors.phone)}
          aria-describedby={errors.phone ? 'register-phone-error' : undefined}
          {...register('phone')}
        />
        {errors.phone ? (
          <p id="register-phone-error" role="alert" className="text-xs text-destructive">
            {errors.phone.message}
          </p>
        ) : null}
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="register-password">Şifre</Label>
        <Input
          id="register-password"
          type="password"
          autoComplete="new-password"
          placeholder="En az 8 karakter"
          aria-invalid={Boolean(errors.password)}
          aria-describedby={errors.password ? 'register-password-error' : 'register-password-hint'}
          {...register('password')}
        />
        {errors.password ? (
          <p id="register-password-error" role="alert" className="text-xs text-destructive">
            {errors.password.message}
          </p>
        ) : (
          <p id="register-password-hint" className="text-xs text-muted-foreground">
            En az 8 karakter; büyük harf, küçük harf ve rakam içermelidir.
          </p>
        )}
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="register-confirmPassword">Şifre tekrarı</Label>
        <Input
          id="register-confirmPassword"
          type="password"
          autoComplete="new-password"
          placeholder="Şifrenizi tekrar girin"
          aria-invalid={Boolean(errors.confirmPassword)}
          aria-describedby={errors.confirmPassword ? 'register-confirmPassword-error' : undefined}
          {...register('confirmPassword')}
        />
        {errors.confirmPassword ? (
          <p id="register-confirmPassword-error" role="alert" className="text-xs text-destructive">
            {errors.confirmPassword.message}
          </p>
        ) : null}
      </div>

      <Button type="submit" className="w-full" size="lg" disabled={registerMutation.isPending}>
        {registerMutation.isPending ? 'Hesap oluşturuluyor...' : 'Kayıt ol'}
      </Button>

      <p className="text-center text-sm text-muted-foreground">
        Zaten hesabınız var mı?{' '}
        <Link
          to={loginLink}
          className="font-medium text-foreground underline underline-offset-4 hover:text-primary/80"
        >
          Giriş yap
        </Link>
      </p>
    </form>
  );
}
