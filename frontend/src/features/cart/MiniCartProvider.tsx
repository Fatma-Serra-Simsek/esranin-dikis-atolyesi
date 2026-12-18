import { useMemo, useState, type ReactNode } from 'react';
import { MiniCartContext } from './MiniCartContext';

export function MiniCartProvider({ children }: { children: ReactNode }) {
  const [open, setOpen] = useState(false);
  const value = useMemo(() => ({ open, setOpen }), [open]);
  return <MiniCartContext.Provider value={value}>{children}</MiniCartContext.Provider>;
}
