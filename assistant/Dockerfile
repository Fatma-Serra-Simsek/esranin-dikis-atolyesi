# Asistan servisi (g8-01). docker compose ile repo kökünden çalıştırılır.
FROM python:3.12-slim

ENV PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1 \
    PIP_NO_CACHE_DIR=1

WORKDIR /app

COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

COPY app ./app

RUN useradd --create-home --uid 10001 assistant
USER assistant

EXPOSE 8001

# Konteyner içinde bütün arayüzlerde dinler; compose dışarıya yalnızca 127.0.0.1:8001'i açar.
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8001"]
