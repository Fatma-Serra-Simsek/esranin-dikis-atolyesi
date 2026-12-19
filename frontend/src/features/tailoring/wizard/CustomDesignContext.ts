import { createContext, type Dispatch } from 'react';
import type { CustomDesignAction, CustomDesignState } from './state';

export type CustomDesignContextValue = {
  state: CustomDesignState;
  dispatch: Dispatch<CustomDesignAction>;
};

export const CustomDesignContext = createContext<CustomDesignContextValue | null>(null);
