**DASHOP – מסמך ארכיטקטורה**

אתר Fullstack לניהול גישה לרשת: שרת ASP.NET Core (.NET 10), לקוח Angular, ונתונים בקבצי JSON.

גרסה 1.0 \| 30.11.2026 \| יהונתן טשבינר

# 1. מטרה והיקף

- המטרה: לבנות אתר Fullstack שמממש את כל המסכים שבעיצוב ה-Figma, כשכל מסך מחובר באמת לשרת.

- לא מממשים את המערכת האמיתית שמאחורי האתר (חסימת מכשירים ברשת). "חסימה" ו"שחרור" הם שינוי סטטוס בקובץ JSON, והנתונים הם נתוני דוגמה.

- אין מסד נתונים ואין Docker. הנתונים נשמרים בקבצי JSON בשרת.

- העיצוב נלקח כמו שהוא מ-Figma, ואין עבודת עיצוב.

- מה שחשוב: מבנה נכון, חלוקה לשכבות, OOP ו-Dependency Injection, ותקשורת תקינה בין הלקוח לשרת.

# 2. המסכים והרכיבים לפי העיצוב

הטבלה מרכזת את כל מה שמופיע בעיצוב, ומה כל מסך דורש מהשרת.

| **מסך** | **רכיבים עיקריים** | **דרישה מהשרת** |
|-------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------|
| Login | לוגו, "Welcome back", שדה אימייל, שדה סיסמה, כפתור Log in, קישור Contact Us, הודעת שגיאה | POST /api/auth/login |
| מעטפת (כל מסך מחובר) | תפריט צד (Home, Stations, Tasks, Admin settings), סרגל עליון (תמונה, שם, תפקיד, כפתור Language, כפתור Hide board), נתיב ניווט (breadcrumb) | אין. פרטי המשתמש מגיעים בתשובת ה-login |
| Stations – Blocked Endpoints | לשוניות, בורר רענון (Refresh: Every 10 s) וכפתור Refresh, חיפוש, Customize Columns, טבלה (בחירה, הרחבת שורה, תפריט "...", מיון לפי Mac), תחתית "Release stations for 10 Hours / 1 hour" | GET /api/stations, POST /api/stations/release |
| Stations – Temporary released | אותה מסגרת, בתוספת עמודת Release time (ספירה לאחור). אותם כפתורי שחרור מחדשים את משך השחרור | GET /api/stations, POST /api/stations/release |
| Admin settings – Users | תפריט משנה (Preferences, Users, Roles ועוד), חיפוש, Show 50, טבלה (Username, First name, Last name, Roles, Segments), כפתורי View (מוצגים בלבד), Add user, מחיקה ועריכה | GET /api/users, POST /api/users |
| חלון Edit user | Username, First name, Last name, Email, כפתורי Close ו-Save | PUT /api/users/{id} |
| חלון Remove user | אזהרה, "Are you sure you want to remove?", כפתורי Cancel ו-Remove | DELETE /api/users/{id} |
| Message board (פאנל צד) | לשוניות Messages ו-Advanced, רשימת הודעות (אייקון לפי סוג, טקסט, שעה), כפתור סגירה | GET /api/messages |
| Home, Tasks ושאר פריטי תפריט ה-Admin | לא קיימים בעיצוב, ולכן לא נבנו בכוונה. עמוד stub אחד עם כותרת והטקסט "This page is not built yet." | אין |

# 3. ה-Stack

| **שכבה** | **טכנולוגיה** | **הסיבה** |
|---------------------------------------|--------------------------------------------------------------------------------------|-------------------------------------------------------------------------------|
| שרת | C# ו-ASP.NET Core Web API על .NET 10 (עם Controllers) | דרישת הפרויקט. Controllers מתאימים לחלוקה לשכבות ול-DI |
| אימות | JWT Bearer (המובנה ב-ASP.NET Core) ו-BCrypt.Net-Next לסיסמאות | פשוט, סטנדרטי, ואין צורך ב-Session בשרת |
| תיעוד API | OpenAPI המובנה ב-.NET 10 | לבדיקת ה-endpoints בלי לקוח |
| נתונים | קבצי JSON בתיקיית Data | דרישת הפרויקט: בלי מסד נתונים |
| לקוח | Angular 22 (Standalone Components, Signals) ו-TypeScript | דרישת הפרויקט |
| לקוח – שירותים | Angular Router, HttpClient, Reactive Forms | מובנים ב-Angular, בלי ספריות נוספות |
| לקוח – עיצוב | CSS רגיל עם משתני עיצוב (tokens) מ-Figma, גופן Rubik | העיצוב מ-Figma, בלי ספריית רכיבים |
| כלים | Node.js 26, npm 11, .NET SDK 10, Angular CLI, VS Code | כבר מותקנים |

**למה לא Express:** הקורס דורש ASP.NET Core בצד השרת, ולכן Express לא נכנס לתמונה.

# 4. ארכיטקטורה כללית

Browser (Angular, :4200)

\| HTTP / JSON (/api -\> proxy)

v

ASP.NET Core API (:5080)

Controllers -\> Services -\> Repositories -\> JsonFileStore\<T\>

\|

v

Data/\*.json

- **הלקוח** לא ניגש לקבצים. כל קריאה ועדכון עוברים דרך ה-API.

- **בשרת** כל שכבה מכירה רק את ה-interface של השכבה שמתחתיה.

- **בפיתוח** ה-Angular רץ על פורט 4200 וה-API על 5080. ה-proxy של Angular מעביר כל בקשה ל-<span dir="ltr">/api לשרת, ולכן אין בעיית CORS.

# 5. Backend

## 5.1 מבנה התיקיות

```
backend/
├── Dashop.slnx
├── Dashop.Api/
│   ├── Program.cs                       DI, JWT, middleware
│   ├── appsettings.json                 JWT, Data path, seed password
│   ├── Controllers/                     Auth, Stations, Users, Messages
│   ├── Services/
│   │   ├── Interfaces/                  IAuthService, IStationService, IUserService, IMessageService
│   │   └── AuthService, StationService, UserService, MessageService, IpAddressComparer, ServiceErrors
│   ├── Repositories/
│   │   ├── Interfaces/                  IUserRepository, IStationRepository, IMessageRepository
│   │   └── JsonUserRepository, JsonStationRepository, JsonMessageRepository
│   ├── Models/                          User, Station, Message, StationStatus, MessageType, Roles
│   ├── Dtos/                            requests, responses, list queries, AllowedRolesAttribute
│   ├── Infrastructure/                  JsonFileStore, PasswordHasher, TokenService (+ interfaces),
│   │                                    UsersSeeder, StationsSeeder, MessagesSeeder, Options/ (Jwt, Data, Seed)
│   ├── Middleware/                      ExceptionHandlingMiddleware, ProblemDetailsAuthorizationHandler (403)
│   ├── Extensions/                      ServiceCollectionExtensions
│   ├── Dashop.Api.http                  כל הבקשות, להרצה מלמעלה למטה
│   └── Data/                            users.json, stations.json, messages.json (נוצרים בהפעלה, לא ב-git)
└── Dashop.Api.Tests/                    xUnit, נשמר מקומית בלבד ואינו חלק מה-repo
```

## 5.2 תפקיד כל שכבה (OOP)

| **שכבה** | **אחריות** | **עיקרון** |
|---------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------|
| Controllers | מקבלים בקשה, מפעילים Service, מחזירים DTO וקוד סטטוס. בלי לוגיקה | אחריות יחידה |
| Services | הלוגיקה של כל מסך (בדיקת סיסמה, שחרור תחנה, כללי משתמשים: ייחודיות, לא מוחקים את עצמך או את ה-Admin האחרון). שגיאה צפויה נזרקת כ-NotFoundException או ConflictException. תלויים רק ב-interfaces | Dependency Inversion |
| Repositories | גישה לנתונים. ה-interface לא חושף שום פרט על קבצים, ולכן אפשר להחליף למימוש אחר (למשל בזיכרון לבדיקות) | הפשטה ופולימורפיזם |
| Models | הישויות. הלוגיקה של הישות בתוכה: <span dir="ltr">Station.Release(hours, now), <span dir="ltr">Station.Block(), <span dir="ltr">Station.IsReleaseExpired(now). השדות עם setter פרטי | הכמסה |
| Dtos | מה שעובר ברשת. הישויות לעולם לא יוצאות מה-API, וה-password hash לא נשלח | הפרדה בין חוזה ל-model |
| Infrastructure | <span dir="ltr">JsonFileStore\<T\> (קריאה וכתיבה בטוחה של קובץ), הצפנת סיסמאות, אפשרויות הגדרה | שימוש חוזר |

**לוח ההודעות לקריאה בלבד:** ההודעות הן נתוני דוגמה שה-seeder כותב בהפעלה הראשונה (8 הודעות, 6 סוגים). שום פעולה לא כותבת הודעות חדשות. ל-<span dir="ltr">IMessageService</span> יש <span dir="ltr">WriteAsync</span>, אבל אף שירות לא קורא לו.

## 5.3 רישום ה-Dependency Injection

הכול נרשם במקום אחד (<span dir="ltr">ServiceCollectionExtensions) ומחובר מ-<span dir="ltr">Program.cs. מחלקות מקבלות את התלויות ב-constructor בלבד.

| **רכיב** | **Lifetime** | **הסבר** |
|-------------------------------------------------------------------------------------|-------------------------------------|---------------------------------------------------------------|
| TimeProvider | Singleton | הזמן מוזרק, כך שאפשר לבדוק פקיעת שחרור |
| JsonFileStore\<T\> | Singleton | מופע אחד לכל קובץ, עם נעילה אחת |
| IUserRepository, IStationRepository, IMessageRepository | Singleton | עוטפים את ה-store |
| IPasswordHasher, ITokenService | Singleton | ללא מצב |
| IAuthService, IUserService, IStationService, IMessageService | Scoped | מופע לכל בקשה |

## 5.4 API

כל ה-routes דורשים token (תקף 60 דקות) חוץ מ-login. יש שני תפקידים: Admin ו-Operator. ניהול משתמשים מותר רק ל-Admin (`[Authorize(Roles = Admin)]`), ו-Operator מקבל 403 ProblemDetails. Stations והודעות פתוחים לכל משתמש מחובר.

| **Method** | **Route** | **בקשה** | **תשובה** |
|-----------------------------------|----------------------------------|----------------------------------------------------------------|----------------------------------------------------------------|
| POST | /api/auth/login | email, password | token ופרטי משתמש. 401 אם שגוי |
| GET | /api/stations | status, search, sortBy, sortDir | רשימת תחנות |
| POST | /api/stations/release | ids, hours (1 או 10) | עדכון הסטטוס ל-Released ו-releasedUntil |
| GET | /api/users | search, sortBy (username בלבד), sortDir, page, pageSize (10/25/50/100) | items, totalCount, page, pageSize |
| POST | /api/users | username, firstName, lastName, email | 201 והמשתמש שנוצר (תפקיד Operator, סיסמה התחלתית מה-appsettings) |
| PUT | /api/users/{id} | אותם שדות, ו-roles אופציונלי (Admin/Operator) | המשתמש המעודכן. 404 אם לא קיים |
| DELETE | /api/users/{id} | | 204. 409 אם מוחקים את עצמך או את ה-Admin האחרון |
| GET | /api/messages | limit (1-100, ברירת מחדל 50) | רשימת הודעות, החדשה ראשונה |

- **חסימה חוזרת:** בכל <span dir="ltr">GET /api/stations תחנה ששחרורה פג חוזרת ל-Blocked ונשמרת בקובץ. אין תהליך רקע.

- **שגיאות:** Middleware אחד הופך כל חריגה לתשובת שגיאה אחידה (ProblemDetails) עם קוד סטטוס מתאים.

- **ולידציה:** באמצעות Data Annotations על ה-DTOs. אימייל ו-username חייבים להיות ייחודיים (409 אם כבר קיים).

# 6. Frontend

## 6.1 מבנה התיקיות

```
frontend/
├── proxy.conf.json                      /api -> http://localhost:5080
└── src/
├── public/images/                       לוגו, איור ה-login, אייקונים (SVG)
└── src/
    ├── styles.css  styles/              tokens, base, breakpoints, icons (mask), scrollbar (.scroll-blue)
    └── app/
        ├── app.config.ts  app.routes.ts
        ├── core/auth/                   auth.service, token-storage.service, auth.interceptor, auth.guard, admin.guard, roles
        ├── layout/                      shell/, sidebar/, topbar/,
        │                                message-board/ (message-board, message-board.store, messages.service, message.model)
        ├── features/
        │   ├── login/                   login.page, login.store
        │   ├── stations/                stations.page, stations.store, stations.service, station.model, station-columns.store,
        │   │                            stations-table/, tabs/, refresh-control/, column-picker/, release-bar/
        │   ├── admin/                   admin-layout/ (כותרת ותפריט משנה),
        │   │                            users/ (users.page, users.store, users.service, user.model, user-form-dialog/, remove-user-dialog/)
        │   └── stub/                    stub.page: Home, Tasks ושאר פריטי ה-Admin ("This page is not built yet.")
        └── shared/                      ui/ (page-header, sort-button), pipes/countdown.pipe, clock/second-clock
```

## 6.2 שכבות ומצב

- **זרימה:** Component מציג, Store מחזיק את מצב המסך (signals), Service מבצע קריאות HTTP, והשרת מחזיר נתונים. רכיב לא מבצע HTTP בעצמו.

- **DI:** הכול ב-<span dir="ltr">inject() ו-<span dir="ltr">providedIn: 'root' לשירותים משותפים (<span dir="ltr">AuthService). כל Store (Login, Stations, Users) מסופק ברמת העמוד, כך שהוא נוצר ונהרס איתו. ה-Store של לוח ההודעות מסופק על ידי הלוח עצמו וטוען פעם אחת בכל פתיחה. מצב ההתחברות הוא signal בשם <span dir="ltr">currentUser</span> ב-<span dir="ltr">AuthService</span>.

- **שלושה קבצים לכל רכיב:** <span dir="ltr">x.ts</span>, <span dir="ltr">x.html</span>, <span dir="ltr">x.css</span> באותו שם בסיס (בעמודים: <span dir="ltr">login.page.ts / .html / .css</span>). ב-<span dir="ltr">@Component</span> משתמשים ב-<span dir="ltr">templateUrl</span> וב-<span dir="ltr">styleUrl</span> בלבד, אף פעם לא ב-<span dir="ltr">template:</span> או <span dir="ltr">styles:</span> בתוך ה-ts, גם לא ברכיב קטן או זמני.

- **פשטות:** לא בונים מראש מחלקות בסיס, הפשטות או רכיבי עזר כלליים. משתפים קוד רק כשלפחות שני מקומות כבר משתמשים בו. ה-CSS הייחודי לעמוד נשאר בקובץ ה-css של העמוד, ובתיקיית <span dir="ltr">styles/</span> נשארים רק דברים גלובליים באמת (tokens, base, breakpoints).

- **בלי NgRx:** לפרויקט בגודל הזה signals מספיקים.

- **Customize Columns:** הבחירה נשמרת ב-localStorage בלבד, בלי השרת.

- **רענון:** בורר הרענון מפעיל טיימר שקורא שוב ל-<span dir="ltr">GET /api/stations. הספירה לאחור של Release time מחושבת בלקוח לפי <span dir="ltr">releasedUntil.

## 6.3 ניתוב והגנות

| **Route** | **מסך** | **הגנה** |
|---------------------------------------|-----------------------------------------------|-----------------------------------------------|
| /login | Login | פתוח |
| /stations/blocked, /stations/released | Stations | authGuard |
| /admin/users | Admin settings – Users | authGuard ו-adminGuard |
| /admin/:section | עמוד בסיסי | authGuard ו-adminGuard |
| /home, /tasks | עמוד בסיסי | authGuard |
| כל כתובת אחרת | הפניה ל-/stations | |

# 7. מבנה קבצי ה-JSON

| **קובץ** | **שדות** |
|---------------------------------|------------------------------------------------------------------------------------------------------------------------------------|
| users.json | id, username, firstName, lastName, email, passwordHash, roles (רשימה), segments (רשימה) |
| stations.json | id, mac, ip, switchDetails, operatingSystem, faculty, blockType, status (Blocked / Released), releasedUntil |
| messages.json | id, type (StationReleased / StationsBlocked / User / Segment / Error / Success), text, createdAt (UTC) |

שמות השדות ב-camelCase, זהים בשרת ובלקוח. בהפעלה ראשונה הקבצים נוצרים מנתוני דוגמה (כ-25 תחנות, 8 משתמשים, 8 הודעות).

# 8. סדר העבודה: מסך אחר מסך

כל שלב כולל Backend ו-Frontend יחד, ומסתיים במסך שעובד מקצה לקצה לפני שעוברים לבא.

| **שלב** | **Frontend** | **Backend** | **בדיקה** |
|---------------------------------------------|---------------------------------------------------------------------|----------------------------------------------------------------------------------|----------------------------------------------|
| 0. הקמה | ניקוי תבנית, proxy, tokens מ-Figma | ניקוי תבנית, פורט 5080, JWT, BCrypt, JsonFileStore | שני הצדדים רצים |
| 1. Login | login.page, auth.service, interceptor, guard | AuthController, AuthService, TokenService, UserRepository | התחברות נכונה ושגויה |
| 2. מעטפת | shell, sidebar, topbar, Log out, ניתוב | אין | ניווט וחסימת לא מחובר |
| 3. Stations Blocked | טבלה, חיפוש, מיון, בחירה, שחרור, רענון | StationsController, StationService, StationRepository | שחרור משנה את הקובץ |
| 4. Stations Released | עמודת Release time, שחרור מחדש | חסימה חוזרת בקריאה | תחנה חוזרת ל-Blocked |
| 5. Users – רשימה | טבלה, חיפוש, מיון, Show, כפתורי View | UsersController (GET) | חיפוש ועימוד |
| 6. Users – פעולות | Add, Edit, Remove, אישור מחיקה | POST, PUT, DELETE, ולידציה | שינוי נשמר בקובץ |
| 7. Message board | פאנל, לשוניות, Hide board | MessagesController, הודעות דוגמה מה-seeder (לקריאה בלבד) | הלוח מציג את 8 הודעות הדוגמה |
| 8. גימור | פריסה קבועה עם גלילה פנימית בטבלאות, README | הסרת endpoint זמני, ניקוי קובץ ה-.http, הוצאת הבדיקות מה-repo | בדיקה בדפדפן ב-1440 / 768 / 360 |

# 9. פקודות עיקריות

\# backend

cd backend/Dashop.Api

dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer

dotnet add package BCrypt.Net-Next

dotnet run \# http://localhost:5080

\# frontend

cd frontend

npm start (ng serve with the proxy) # http://localhost:4200

# 10. הנחות והחלטות

בעיצוב אין הנחיות לגבי הנושאים הבאים, ולכן אלה ההחלטות המוצעות:

| **נושא** | **החלטה** |
|-----------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------|
| הרשאות | Admin רואה הכול. Operator רואה Stations ולוח ההודעות, בלי Admin settings (adminGuard בלקוח, 403 בשרת) |
| Add user | אותם ארבעה שדות כמו Edit user. סיסמה התחלתית מוגדרת ב-appsettings (לדמו) |
| כפתורי View (Roles, Segments) | מוצגים לפי העיצוב ולא עושים כלום, בכוונה: לחלון אין עיצוב |
| Advanced בלוח ההודעות | הלשונית מוצגת ומראה "No messages". כל ההודעות מוצגות בלשונית Messages |
| תפריט "..." בשורת תחנה | מוצג לפי העיצוב ולא עושה כלום, בכוונה: לתפריט אין עיצוב. שחרור נעשה מסרגל השחרור בתחתית |
| הרחבת שורה (חץ) | מוצג לפי העיצוב ולא עושה כלום, בכוונה: לשורה המורחבת אין עיצוב |
| Language | כפתור מוצג לפי העיצוב. החלפת שפה אינה בהיקף |
| עמודת Faculty | נשארת בשם מהעיצוב (סיבת החסימה) |
| עמודים שאינם בעיצוב (Home, Tasks ופריטי Admin) | לא נבנו בכוונה. עמוד stub אחד עם כותרת והטקסט "This page is not built yet." |
| שגיאות כתיב בתפריט | "Cahce" ו-"KeyCloack" מתוקנים ל-Cache ו-KeyCloak |
