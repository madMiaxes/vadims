# Спецификация: Платформа обмена информацией студент-преподаватель

## 1. Общее описание

**Название:** EduExchange
**Тип:** Веб-приложение (Blazor Server)
**Назначение:** Платформа для коммуникации между студентами и преподавателями: обмен сообщениями, файлами, объявлениями, назначение заданий
**Целевая среда:** Локальная сеть + MS SQL Server

---

## 2. Архитектура приложения

### 2.1 Слои приложения
```
┌─────────────────────────────────────┐
│         Presentation (UI)          │
│    Pages / Components / Layouts    │
├─────────────────────────────────────┤
│         Business Logic             │
│         Services                  │
├─────────────────────────────────────┤
│         Data Access               │
│     Repositories / DbContext      │
├─────────────────────────────────────┤
│         Database                  │
│         MS SQL Server            │
└─────────────────────────────────────┘
```

### 2.2 Технологический стек
- **.NET 8.0** (LTS)
- **ASP.NET Core 8.0 Blazor Server**
- **Entity Framework Core 8.0** (MS SQL provider)
- **Microsoft SQL Server** (2019+)
- **Bootstrap 5** (стилизация)

### 2.3 Структура проекта
```
EduExchange/
├── Data/
│   ├── AppDbContext.cs
│   └── Migrations/
├── Domain/
│   └── Entities/
│       ├── User.cs
│       ├── Group.cs
│       ├── Message.cs
│       ├── Announcement.cs
│       └── Assignment.cs
├── Services/
│   ├── Interfaces/
│   └── Implementations/
├── Repositories/
│   ├── Interfaces/
│   └── Implementations/
├── Pages/
│   ├── Index.razor
│   ├── Login.razor
│   ├── Chat.razor
│   ├── Announcements.razor
│   ├── Assignments.razor
│   └── Admin/
├── Components/
│   ├── Layout/
│   ├── NavMenu.razor
│   └── ...
└── Appsettings.json
```

---

## 3. Модель данных (сущности БД)

### 3.1 Таблицы

#### Users (Пользователи)
| Поле | Тип | Ограничения |
|------|-----|-------------|
| Id | int | PK, IDENTITY |
| Username | nvarchar(50) | NOT NULL, UNIQUE |
| PasswordHash | nvarchar(256) | NOT NULL |
| FullName | nvarchar(100) | NOT NULL |
| Email | nvarchar(100) | NULL |
| Role | int | NOT NULL (0=Student, 1=Teacher, 2=Admin) |
| GroupId | int | FK -> Groups.Id, NULL |
| CreatedAt | datetime | NOT NULL |
| IsActive | bit | NOT NULL, DEFAULT 1 |

#### Groups (Группы)
| Поле | Тип | Ограничения |
|------|-----|-------------|
| Id | int | PK, IDENTITY |
| Name | nvarchar(50) | NOT NULL, UNIQUE |
| Description | nvarchar(256) | NULL |
| CreatedAt | datetime | NOT NULL |

#### Messages (Сообщения)
| Поле | Тип | Ограничения |
|------|-----|-------------|
| Id | int | PK, IDENTITY |
| SenderId | int | FK -> Users.Id, NOT NULL |
| ReceiverId | int | FK -> Users.Id, NOT NULL |
| Content | nvarchar(max) | NOT NULL |
| IsRead | bit | NOT NULL, DEFAULT 0 |
| CreatedAt | datetime | NOT NULL |
| ReplyToId | int | FK -> Messages.Id, NULL |

#### Announcements (Объявления)
| Поле | Тип | Ограничения |
|------|-----|-------------|
| Id | int | PK, IDENTITY |
| Title | nvarchar(200) | NOT NULL |
| Content | nvarchar(max) | NOT NULL |
| AuthorId | int | FK -> Users.Id, NOT NULL |
| TargetGroupId | int | FK -> Groups.Id, NULL (для всех = NULL) |
| Priority | int | NOT NULL DEFAULT 0 (0=Normal, 1=Important, 2=Urgent) |
| CreatedAt | datetime | NOT NULL |
| ExpiresAt | datetime | NULL |

#### Assignments (Задания)
| Поле | Тип | Ограничения |
|------|-----|-------------|
| Id | int | PK, IDENTITY |
| Title | nvarchar(200) | NOT NULL |
| Description | nvarchar(max) | NOT NULL |
| AuthorId | int | FK -> Users.Id, NOT NULL |
| TargetGroupId | int | FK -> Groups.Id, NOT NULL |
| DueDate | datetime | NOT NULL |
| MaxScore | int | NOT NULL DEFAULT 100 |
| CreatedAt | datetime | NOT NULL |
| IsActive | bit | NOT NULL DEFAULT 1 |

#### AssignmentSubmissions (Ответы на задания)
| Поле | Тип | Ограничения |
|------|-----|-------------|
| Id | int | PK, IDENTITY |
| AssignmentId | int | FK -> Assignments.Id, NOT NULL |
| StudentId | int | FK -> Users.Id, NOT NULL |
| Content | nvarchar(max) | NULL |
| FilePath | nvarchar(500) | NULL |
| Score | int | NULL |
| Feedback | nvarchar(max) | NULL |
| SubmittedAt | datetime | NOT NULL |
| GradedAt | datetime | NULL |

---

## 4. Функциональные требования

### 4.1 Аутентификация и авторизация
- [ ] Вход по логину/паролю
- [ ] Разграничение ролей: Student, Teacher, Admin
- [ ] Сессия сохраняется между запросами
- [ ] Защита страниц по ролям

### 4.2 Чат (сообщения)
- [ ] Список диалогов (все对话ы пользователя)
- [ ] Отправка/получение сообщений в реальном времени
- [ ] Индикатор непрочитанных сообщений
- [ ] Отметка "прочитано"

### 4.3 Объявления
- [ ] Лента объявлений (общие + по группе)
- [ ] Создание объявлений (только преподаватели)
- [ ] Приоритеты: Normal, Important, Urgent
- [ ] Срок действия объявления

### 4.4 Задания
- [ ] Список заданий группы
- [ ] Создание задания (только преподаватели)
- [ ] Загрузка ответов (студенты)
- [ ] Проверка и выставление оценок (преподаватели)
- [ ] Срок сдачи

### 4.5 Админ-панель
- [ ] Управление пользователями
- [ ] Управление группами
- [ ] Назначение преподавателей

---

## 5. Интерфейс пользователя

### 5.1 Стилизация
- Bootstrap 5 (CDN)
- Цветовая схема:
  - Primary: #2563eb (синий)
  - Secondary: #64748b (серый)
  - Accent: #10b981 (зеленый для успеха)
  - Danger: #ef4444 (красный для важного)
- Темная тема по умолчанию

### 5.2 Компоненты
- Навигационное меню (sidebar)
- Карточки объявлений
- Список сообщений
- Формы ввода
- Модальные окна
- Toast-уведомления

### 5.3 Адаптивность
- Desktop: боковая панель навигации
- Mobile: верхня�� панель + hamburger menu

---

## 6. Конфигурация

### 6.1 appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=EduExchange;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "AppSettings": {
    "SiteName": "EduExchange",
    "AdminUsername": "admin",
    "AdminPassword": "admin123"
  }
}
```

### 6.2 Запуск
- Порт по умолчанию: 5000
- URL: http://localhost:5000
- Для сети: указать IP сервера

---

## 7. миграции БД

### Скрипт создания БД ( initially)
```sql
CREATE DATABASE EduExchange;
USE EduExchange;
-- Таблицы создаются через EF Core Migrations
```

---

## 8. Критерии приемки

### Функциональные
- [ ] Пользователь может войти в систему
- [ ] Студент видит свои диалоги и может писать преподавателю
- [ ] Преподаватель может создавать объявления и задания
- [ ] Все роли корректно разграничены

### Технические
- [ ] Приложение собирается без ошибок
- [ ] База данных создается миграцией
- [ ] Приложение запускается на localhost:5000
- [ ] Доступно с других устройств в сети

### Визуальные
- [ ] Используется Bootstrap 5
- [ ] Есть навигационное меню
- [ ] Есть главная страница с информацией