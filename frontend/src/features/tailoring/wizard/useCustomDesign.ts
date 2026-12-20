import { useContext } from 'react';
import { CustomDesignContext, type CustomDesignContextValue } from './CustomDesignContext';

export function useCustomDesign(): CustomDesignContextValue {
  const context = useContext(CustomDesignContext);
  if (!context) {
    throw new Error('useCustomDesign, CustomDesignProvider içinde kullanılmalıdır.');
  }
  return context;
}
