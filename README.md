# PDF Processing API

Система для обработки PDF-файлов с извлечением текста. Состоит из API Gateway и фонового worker'а, общающихся через RabbitMQ.

## Архитектура

- **ApiGateway** — ASP.NET Core Web API (порт 5072)
- **BackgroundWorker** — .NET Worker (обрабатывает PDF в фоне)
- **PostgreSQL** — хранение метаданных и извлечённого текста
- **RabbitMQ** — очередь сообщений между сервисами
- **SEQ** — централизованные логи (порт 5342)

## Установка на сервере

```bash
# Копируем проект на сервер
scp -r D:/project/pdfApi root@<SERVER>:/root/pdfApi

# Подключаемся к серверу
ssh root@<SERVER>

# Запускаем контейнеры
cd /root/pdfApi
docker-compose up -d
```

## API Endpoints

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| POST | `/api/pdf/upload` | Загрузить PDF-файл |
| GET | `/api/pdf` | Список всех документов |
| GET | `/api/pdf/{id}/content` | Получить извлечённый текст |

### Примеры запросов

**Загрузить PDF:**
```bash
curl -X POST http://localhost:5072/api/pdf/upload \
  -F "file=@/root/pdfApi/pdfApi/pdf4tests/test.pdf"
```

**Список файлов:**
```bash
curl http://localhost:5072/api/pdf
```

**Получить текст (по ID):**
```bash
curl http://localhost:5072/api/pdf/c27691bc-506e-4c2d-990f-6866bb5d272b/content
```

## Доступ к сервисам

| Сервис | URL | Логин/Пароль |
|--------|-----|--------------|
| Swagger UI | `http://<SERVER>:5072/swagger` | — |
| RabbitMQ Management | `http://<SERVER>:15672` | log / pass |
| SEQ (логи) | `http://<SERVER>:5342` | — |
| Docker Admin | `https://<SERVER>:9443` | login / password |

## Структура проекта

```
pdfApi/
├── ApiGateway/          # Web API (загрузка файлов, API endpoints)
├── BackgroundWorker/    # Фоновый worker (обработка PDF)
├── Shared/              # Общие модели и сообщения
├── docker-compose.yml   # Конфигурация контейнеров
└── pdfApi.sln           # Решение Visual Studio
```

## Технологии

- **.NET 8** (ASP.NET Core, Worker Services)
- **MassTransit** — работа с RabbitMQ
- **Entity Framework Core** — PostgreSQL
- **PdfPig** — извлечение текста из PDF
- **Serilog + SEQ** — логирование
- **Docker + Docker Compose** — контейнеризация
