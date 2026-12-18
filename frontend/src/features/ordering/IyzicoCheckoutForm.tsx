import { useEffect, useRef } from 'react';

export type IyzicoCheckoutFormProps = {
  /** checkout yanıtındaki checkoutFormContent (HTML ve script). */
  content: string;
};

/**
 * iyzico ödeme formunu yerleştirir. innerHTML ile eklenen script'ler çalışmadığı için
 * her script yeni bir öğe olarak DOM'a yeniden eklenir; sayfadan çıkınca hepsi temizlenir.
 */
export function IyzicoCheckoutForm({ content }: IyzicoCheckoutFormProps) {
  const containerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const container = containerRef.current;
    if (!container) return;

    container.innerHTML = content;
    const addedScripts: HTMLScriptElement[] = [];
    container.querySelectorAll('script').forEach((original) => {
      const script = document.createElement('script');
      for (const attribute of Array.from(original.attributes)) {
        script.setAttribute(attribute.name, attribute.value);
      }
      script.text = original.text;
      original.remove();
      document.body.appendChild(script);
      addedScripts.push(script);
    });

    return () => {
      addedScripts.forEach((script) => script.remove());
      container.innerHTML = '';
      // iyzico betiği global iyziInit değişkenini bırakır; aynı sekmede ikinci form
      // açılabilsin diye bileşen kapanırken sıfırlanır. iyzico bunu silinemez
      // (non-configurable) tanımladığı için delete hata verir; undefined atanır.
      // Özellik ileride salt okunur yapılırsa atama da hata verir; cleanup yarıda kalmasın diye yutulur.
      try {
        (window as unknown as Record<string, unknown>).iyziInit = undefined;
      } catch {
        // Sıfırlanamazsa yoksay.
      }
    };
  }, [content]);

  return <div id="iyzipay-checkout-form" className="responsive" ref={containerRef} />;
}
