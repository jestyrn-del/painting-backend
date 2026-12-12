# Локальная проверка MVP

Нужны Docker Desktop с Compose v2 и Node.js 24. Обе ветки называются `codex/painting-mvp`. Команды ниже рассчитаны на PowerShell и новые папки. Существующую рабочую копию GitLab можно оставить без изменений.

```powershell
git clone -b codex/painting-mvp https://github.com/jestyrn-del/painting-backend.git backend-mvp
git clone -b codex/painting-mvp https://github.com/jestyrn-del/painting.git frontend-mvp
cd backend-mvp
$env:MVP_JWT_KEY = [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
$env:MVP_ADMIN_PASSWORD = Read-Host "Пароль локального администратора"
docker compose -f compose.mvp.yml up -d --build
docker compose -f compose.mvp.yml logs api
cd ../frontend-mvp
npm ci
npm run dev
```

Используйте уникальный тестовый пароль от 8 символов с цифрой, заглавной и строчной латинскими буквами. Указанный пароль задаётся только при первом создании администратора. Переменные действуют в текущем терминале. При смене ключа JWT потребуется заново войти.

1. Войдите на http://localhost:5173/admin-login как admin@example.test. В «Уведомлениях» сохраните адрес notify@example.test.
2. Отправьте с главной страницы расчёт с email и файлом, заказ звонка и запись на визит. Используйте вымышленные данные.
3. Проверьте http://localhost:8025. Mailpit перехватывает все письма без внешней доставки.
4. На http://localhost:5173/admin/requests откройте расчёт, скачайте файл, отправьте ответ и проверьте его в Mailpit. Для заявки без почты запишите результат звонка. После обработки повторный ответ блокируется.

Для автопроверки при работающем Vite на порту 5173 откройте PowerShell в backend-mvp. Скрипт создаёт заявки и меняет адрес уведомлений, поэтому запускайте его только на изолированном тестовом стенде.

```powershell
$env:MVP_ADMIN_PASSWORD = Read-Host "Пароль локального администратора"
$env:MVP_LOCAL_SMOKE = "yes"
node tests/mvp.mjs
```

Остановите Vite через Ctrl+C. В исходном терминале в папке backend-mvp выполните `docker compose -f compose.mvp.yml down`. Файлы и база останутся в именованных томах.

## Перед публикацией

Этот Compose предназначен только для локального теста. Для рабочего сервера задайте отдельные PostgreSQL, JWT, администратора и постоянное хранилище. Если Storage__Directory не указан, используются существующие настройки S3. Перед обновлением сделайте резервную копию и примените миграции EF Core до запуска API. Автоматическое применение включено только при ApplyMigrations=true.

Задайте Smtp__Host, Smtp__From, Smtp__User, Smtp__Password, Smtp__Port=587 и Smtp__StartTls=true для сервера с STARTTLS. Секреты храните вне Git. Адрес получателя задаёт администратор. До настройки новые уведомления ждут в базе. При сбое SMTP повтор происходит примерно через две минуты. Если сервер остановится между приёмом письма и обновлением БД, уведомление может повториться. Для ответа в статусе Sending после аварии проверьте журнал почтового провайдера перед ручным исправлением статуса. Статус Answered означает приём SMTP-сервером.

Разместите [интерфейс](https://github.com/jestyrn-del/painting/blob/codex/painting-mvp/MVP.md) и API на одном HTTPS-домене. Ограничьте частоту публичных запросов на прокси. Для приглашений новых администраторов в проекте остался демонстрационный сервис. Для MVP используйте первоначального администратора.

## Обновление таблицы и редактора заявок

Миграция RequestEditorAndArchive добавляет два необязательных поля ArchivedAt и ReplyHtml. Старые ответы остаются доступны как обычный текст. Для локального Compose пересоберите API с теми же переменными окружения. Удалять тома не требуется.

Изменение статуса выполняется через PATCH /api/requests/{id}/status с полями previous и status. Поддерживаются New, InProgress, Completed и Cancelled. Ответ разрешён один раз из New или InProgress. Архив переключается через PUT /api/requests/{id}/archive с JSON true или false. Список архивных заявок доступен через GET /api/requests?archived=true. Уведомления для архивных заявок приостанавливаются до восстановления.
