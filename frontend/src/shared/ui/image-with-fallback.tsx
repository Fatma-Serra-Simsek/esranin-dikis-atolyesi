import { useState, type ImgHTMLAttributes } from 'react';
import { assetUrl } from '@/shared/lib/asset-url';
import { cn } from '@/shared/lib/utils';

export type ImageWithFallbackProps = Omit<ImgHTMLAttributes<HTMLImageElement>, 'src'> & {
  src?: string | null;
  alt: string;
  fallbackSrc?: string;
};

export function ImageWithFallback({
  src,
  alt,
  fallbackSrc = '/placeholder.svg',
  className,
  onError,
  ...props
}: ImageWithFallbackProps) {
  const [failedSrc, setFailedSrc] = useState<string | null>(null);
  const resolvedSrc = src ? assetUrl(src) : '';
  const showFallback = !resolvedSrc || failedSrc === resolvedSrc;
  const activeSrc = showFallback ? fallbackSrc : resolvedSrc;

  return (
    <img
      src={activeSrc}
      alt={alt}
      className={cn('object-cover', className)}
      onError={(event) => {
        if (!showFallback) {
          setFailedSrc(resolvedSrc);
        }
        onError?.(event);
      }}
      {...props}
    />
  );
}
