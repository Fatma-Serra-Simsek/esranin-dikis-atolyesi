import { Navigate, Outlet, useLocation } from 'react-router';
import {
  CustomDesignProvider,
  WizardSteps,
  firstIncompleteStepBefore,
  stepFromPath,
  useCustomDesign,
} from '@/features/tailoring';

/**
 * Özel dikim sihirbazı (g6-07): başlık, adım göstergesi ve adımın içeriği. Önceki adımı eksik bir
 * adıma adresle gelinirse ilk eksik adıma yönlendirir.
 */
export function CustomDesignPage() {
  return (
    <CustomDesignProvider>
      <CustomDesignLayout />
    </CustomDesignProvider>
  );
}

function CustomDesignLayout() {
  const { state } = useCustomDesign();
  const location = useLocation();
  const step = stepFromPath(location.pathname);

  if (step) {
    const missing = firstIncompleteStepBefore(state, step.key);
    if (missing) {
      return <Navigate to={missing.path} replace />;
    }
  }

  return (
    <div className="space-y-5 md:space-y-7">
      <div className="space-y-4">
        <h1 className="text-center font-sans text-sm font-semibold tracking-wide text-muted-foreground uppercase">
          Özel dikim
        </h1>
        {step ? (
          <div className="mx-auto max-w-2xl">
            <WizardSteps current={step.key} />
          </div>
        ) : null}
      </div>
      <Outlet />
    </div>
  );
}

/** /ozel-dikim, sorgu parametreleriyle birlikte model adımına yönlenir. */
export function CustomDesignIndexRedirect() {
  const location = useLocation();
  return <Navigate to={{ pathname: '/ozel-dikim/model', search: location.search }} replace />;
}
