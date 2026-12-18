import { useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { ArrowRight, Plus } from 'lucide-react';
import { useNavigate } from 'react-router';
import { toast } from 'sonner';
import {
  AddressCard,
  AddressForm,
  CheckoutFrame,
  readCheckoutAddressId,
  writeCheckoutAddressId,
  type AddressFormValues,
} from '@/features/ordering';
import type { Address } from '@/shared/api/generated/model';
import {
  getListAddressesQueryKey,
  useCreateAddress,
  useDeleteAddress,
  useListAddresses,
  useUpdateAddress,
} from '@/shared/api/generated/ordering/ordering';
import { isApiError } from '@/shared/api/http';
import { Button } from '@/shared/ui/button';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';
import { useCheckoutContext } from './checkoutContext';

type FormMode = { kind: 'closed' } | { kind: 'create' } | { kind: 'edit'; address: Address };

function toFormValues(address: Address): AddressFormValues {
  return {
    title: address.title,
    fullName: address.fullName,
    phone: address.phone,
    city: address.city,
    district: address.district,
    addressLine: address.addressLine,
    isDefault: address.isDefault,
  };
}

/** Ödeme adım 1: teslimat adresi (taslak 06a). */
export function CheckoutAddressPage() {
  const { cart } = useCheckoutContext();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { data: addresses, isLoading, isError, refetch } = useListAddresses();
  const createAddress = useCreateAddress();
  const updateAddress = useUpdateAddress();
  const deleteAddress = useDeleteAddress();
  const [storedId, setStoredId] = useState(readCheckoutAddressId);
  const [formMode, setFormMode] = useState<FormMode>({ kind: 'closed' });

  const list = addresses ?? [];
  // Kayıtlı seçim listede yoksa varsayılan adres önceden seçilir.
  const selectedId =
    list.find((address) => address.id === storedId)?.id ??
    list.find((address) => address.isDefault)?.id ??
    list[0]?.id;
  const showForm = formMode.kind !== 'closed' || (!isLoading && !isError && list.length === 0);

  const select = (id: string) => {
    setStoredId(id);
    writeCheckoutAddressId(id);
  };

  const refreshAddresses = () =>
    queryClient.invalidateQueries({ queryKey: getListAddressesQueryKey() });

  const handleCreate = async (values: AddressFormValues) => {
    const created = await createAddress.mutateAsync({ data: values });
    await refreshAddresses();
    select(created.id);
    setFormMode({ kind: 'closed' });
    toast.success('Adres eklendi.');
  };

  const handleUpdate = async (id: string, values: AddressFormValues) => {
    await updateAddress.mutateAsync({ id, data: values });
    await refreshAddresses();
    setFormMode({ kind: 'closed' });
    toast.success('Adres güncellendi.');
  };

  const handleDelete = (address: Address) => {
    deleteAddress.mutate(
      { id: address.id },
      {
        onSuccess: () => {
          void refreshAddresses();
          toast.success('Adres silindi.');
        },
        onError: (error) =>
          toast.error(isApiError(error) ? (error.detail ?? error.title) : 'Adres silinemedi.'),
      },
    );
  };

  const goNext = () => {
    if (!selectedId) return;
    writeCheckoutAddressId(selectedId);
    void navigate('/odeme/ozet');
  };

  return (
    <CheckoutFrame
      step={1}
      title="Teslimat Adresi Seçin"
      cart={cart}
      summaryAction={
        <Button
          type="button"
          size="lg"
          className="w-full"
          disabled={!selectedId || showForm}
          onClick={goNext}
        >
          Devam et
          <ArrowRight aria-hidden="true" />
        </Button>
      }
    >
      {isLoading ? (
        <div className="space-y-3" aria-label="Adresler yükleniyor">
          <Skeleton className="h-24 w-full rounded-xl" />
          <Skeleton className="h-24 w-full rounded-xl" />
        </div>
      ) : isError ? (
        <ErrorState onRetry={() => void refetch()} />
      ) : (
        <>
          {list.length > 0 ? (
            <ul className="space-y-3" aria-label="Kayıtlı adresler">
              {list.map((address) => (
                <AddressCard
                  key={address.id}
                  address={address}
                  selected={address.id === selectedId}
                  disabled={deleteAddress.isPending}
                  onSelect={() => select(address.id)}
                  onEdit={() => setFormMode({ kind: 'edit', address })}
                  onDelete={() => handleDelete(address)}
                />
              ))}
            </ul>
          ) : null}

          {showForm ? (
            <section className="space-y-4 rounded-xl border border-border bg-card p-4 sm:p-5">
              <h2 className="font-sans text-lg font-medium">
                {formMode.kind === 'edit' ? 'Adresi düzenle' : 'Yeni adres ekle'}
              </h2>
              {formMode.kind === 'edit' ? (
                <AddressForm
                  key={formMode.address.id}
                  defaultValues={toFormValues(formMode.address)}
                  submitLabel="Kaydet"
                  isPending={updateAddress.isPending}
                  onSubmit={(values) => handleUpdate(formMode.address.id, values)}
                  onCancel={() => setFormMode({ kind: 'closed' })}
                />
              ) : (
                <AddressForm
                  submitLabel="Adresi kaydet"
                  isPending={createAddress.isPending}
                  onSubmit={handleCreate}
                  onCancel={list.length > 0 ? () => setFormMode({ kind: 'closed' }) : undefined}
                />
              )}
            </section>
          ) : (
            <Button type="button" variant="outline" onClick={() => setFormMode({ kind: 'create' })}>
              <Plus aria-hidden="true" />
              Yeni adres ekle
            </Button>
          )}
        </>
      )}
    </CheckoutFrame>
  );
}
