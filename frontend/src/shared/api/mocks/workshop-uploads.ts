import { http, HttpResponse } from 'msw';

const MAX_UPLOAD_BYTES = 5 * 1024 * 1024;
let uploadCounter = 1;

export const workshopUploadHandlers = [
  http.post('*/api/workshop/uploads', async ({ request }) => {
    const formData = await request.formData();
    const file = formData.get('file');
    const target = formData.get('target');

    if (!(file instanceof File) || file.size === 0) {
      return HttpResponse.json(
        {
          type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
          title: 'Doğrulama hatası',
          status: 400,
          detail: 'Gönderilen bilgilerde hata var.',
          code: 'Common.Validation',
          errors: { file: ['Görsel dosyası zorunludur.'] },
        },
        { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
      );
    }

    if (target !== 'Product' && target !== 'Fabric') {
      return HttpResponse.json(
        {
          type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
          title: 'Doğrulama hatası',
          status: 400,
          detail: 'Gönderilen bilgilerde hata var.',
          code: 'Common.Validation',
          errors: { target: ['Hedef yalnızca Product veya Fabric olabilir.'] },
        },
        { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
      );
    }

    if (file.size > MAX_UPLOAD_BYTES) {
      return HttpResponse.json(
        {
          type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
          title: 'Doğrulama hatası',
          status: 400,
          detail: 'Görsel en fazla 5 MB olabilir.',
          code: 'Catalog.ImageTooLarge',
        },
        { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
      );
    }

    const folder = target === 'Product' ? 'products' : 'fabrics';
    const current = uploadCounter++;
    return HttpResponse.json({ url: `/uploads/${folder}/ornek-${current}.webp` }, { status: 201 });
  }),
];
