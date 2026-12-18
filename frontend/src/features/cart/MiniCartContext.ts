import { createContext, useContext } from 'react';

export type MiniCartContextValue = {
  open: boolean;
  setOpen: (open: boolean) => void;
};

export const MiniCartContext = createContext<MiniCartContextValue | null>(null);

export function useMiniCart(): MiniCartContextValue {
  const context = useContext(MiniCartContext);
  if (!context) {
    throw new Error('useMiniCart yalnızca MiniCartProvider içinde kullanılabilir.');
  }
  return context;
}
