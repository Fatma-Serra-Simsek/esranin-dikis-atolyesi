/** Yer tutucu: "Teklif talebiniz alındı" sayfası g6-15'te yazılır. */
export function RequestReceivedStep() {
  return (
    <section aria-labelledby="wizard-step-title" className="space-y-2 py-6">
      <h2 id="wizard-step-title" className="font-heading text-2xl font-semibold">
        Teklif talebiniz alındı
      </h2>
      <p className="text-sm text-muted-foreground">Bu sayfa hazırlanıyor.</p>
    </section>
  );
}
