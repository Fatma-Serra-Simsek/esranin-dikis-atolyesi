import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { toast } from 'sonner';
import { useLogin } from '@/shared/api/generated/identity/identity';
import { Button } from '@/shared/ui/button';
import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';
import { handleIdentityApiError } from './formErrors';
import { sanitizeReturnPath } from './redirect';
import { loginSchema, type LoginFormValues } from './schemas';
import { useSession } from './useSession';

export function LoginForm() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { setSession } = useSession();
  const loginMutation = useLogin();

  const returnParam = searchParams.get('donus');
  const redirectTarget = sanitizeReturnPath(returnParam);
  const registerLink = returnParam ? `/kayit?donus=${encodeURIComponent(returnParam)}` : '/kayit';

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: {
      email: '',
      password: '',
    },
  });

  const onSubmit = handleSubmit((values) => {
    loginMutation.mutate(
      {
        data: {
          email: values.email,
          password: values.password,
        },
      },
      {
        onSuccess: (authResponse) => {
          setSession(authResponse);
          toast.success('Giriş yapıldı.');
          void navigate(redirectTarget, { replace: true });
        },
        onError: (error) => {
          handleIdentityApiError(error, setError, ['email', 'password']);
        },
      },
    );
  });

  return (
    <form onSubmit={onSubmit} noValidate className="space-y-4">
      <div className="space-y-1.5">
        <Label htmlFor="login-email">E-posta</Label>
        <Input
          id="login-email"
          type="email"
          autoComplete="email"
          placeholder="ornek@eposta.com"
          aria-invalid={Boolean(errors.email)}
          aria-describedby={errors.email ? 'login-email-error' : undefined}
          {...register('email')}
        />
        {errors.email ? (
          <p id="login-email-error" role="alert" className="text-xs text-destructive">
            {errors.email.message}
          </p>
        ) : null}
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="login-password">Şifre</Label>
        <Input
          id="login-password"
          type="password"
          autoComplete="current-password"
          placeholder="••••••••"
          aria-invalid={Boolean(errors.password)}
          aria-describedby={errors.password ? 'login-password-error' : undefined}
          {...register('password')}
        />
        {errors.password ? (
          <p id="login-password-error" role="alert" className="text-xs text-destructive">
            {errors.password.message}
          </p>
        ) : null}
      </div>

      <Button type="submit" className="w-full" size="lg" disabled={loginMutation.isPending}>
        {loginMutation.isPending ? 'Giriş yapılıyor...' : 'Giriş yap'}
      </Button>

      <p className="text-center text-sm text-muted-foreground">
        Hesabınız yok mu?{' '}
        <Link
          to={registerLink}
          className="font-medium text-foreground underline underline-offset-4 hover:text-primary/80"
        >
          Kayıt ol
        </Link>
      </p>
    </form>
  );
}
