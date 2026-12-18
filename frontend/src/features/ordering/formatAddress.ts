export function formatAddressLine(address: {
  addressLine: string;
  district: string;
  city: string;
}): string {
  return `${address.addressLine}, ${address.district} / ${address.city}`;
}
