function readRequired(name: string, value: string | undefined): string {
  if (!value) {
    throw new Error(
      `${name} ortam değişkeni tanımlı değil. frontend/.env.example dosyasını .env olarak kopyalayıp değeri doldurun.`,
    );
  }
  return value;
}

export const env = {
  apiBaseUrl: readRequired('VITE_API_BASE_URL', import.meta.env.VITE_API_BASE_URL),
  useMocks: import.meta.env.DEV && import.meta.env.VITE_USE_MOCKS === 'true',
} as const;
