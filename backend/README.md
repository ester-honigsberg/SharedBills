# SharedBills – Backend (.NET)

## הפעלה ראשונה (מסד נתונים חדש)

    cd SharedBills.Api
    dotnet ef migrations add InitialCreate
    dotnet ef database update
    dotnet run

בדיקות: `dotnet test` (מתיקיית backend). Swagger זמין במצב Development בכתובת `/swagger`.

## שליחת מיילים

בסיום חישוב (`POST /api/Calculations`) נוצר דוח נפרד לכל סוג מונה (חשמל / מים)
ונשמר בתור (`EmailOutbox`) עבור השותף הראשי והשותף שחושב.
שירות רקע שולח את ההודעות הממתינות כשיש חיבור לשרת המייל; בלי אינטרנט הן פשוט מחכות.

הגדרה: העתיקי את `SharedBills.Api/appsettings.Local.example.json` ל-`appsettings.Local.json`
(הקובץ לא נכנס ל-git) ומלאי שרת SMTP ופרטי תשלום. ב-Gmail יש להשתמש ב-App Password.

נקודות קצה: `GET /api/EmailOutbox`, `GET /api/EmailOutbox/{id}/preview` (הצגת הדוח כ-HTML),
`POST /api/EmailOutbox/send-now`, `POST /api/EmailOutbox/{id}/retry`.

## כללי תאריכים וקריאות

- **טווח כולל:** "מתאריך" ו"עד תאריך" נכללים בתקופה (1/10 עד 31/10 = 31 ימים).
- **אין חפיפה:** תקופות עוקבות לא חולקות תאריך. תקופה חדשה מתחילה ביום שאחרי סיום הקודמת.
- **קריאות:** קריאה קודמת לא יכולה להיות נמוכה מהקריאה האחרונה שנרשמה בתאריכים מוקדמים יותר.
  כשהתקופות צמודות (היום שאחרי), הקריאה הקודמת חייבת להיות זהה לקריאה הנוכחית של התקופה הקודמת.
- **החלפת מונה:** מסמנים "מונה חדש" בתקופה שבה החל המונה החדש, ומזינים בקריאה הקודמת את
  הקריאה ההתחלתית שלו. בדיקות הרציפות מול התקופה הקודמת מדולגות.

הבדיקות נמצאות ב-`SharedBills.Tests` (`MeterReadingValidatorTests`, `UtilityCalculatorTests`).

## עדכון מבנה המסד

שדה `IsMeterReplacement` נוסף לטבלת הקריאות, ולכן צריך מיגרציה:

    dotnet ef migrations add AddMeterReplacement
    dotnet ef database update

## העוזר החכם (AI Agent)
עוזר שיחה שמשתמש ב-Claude API (Tool Use) כדי לקרוא נתונים, לזהות חריגות ולהכין חישובים.

- הגדרה: ב-`appsettings.Local.json` מוסיפים `"Agent": { "ApiKey": "sk-ant-..." }`, או מגדירים משתנה סביבה `ANTHROPIC_API_KEY`. בלי מפתח – העוזר מוצג כלא מוגדר ושאר המערכת פועלת כרגיל.
- דורש אינטרנט. שאר המערכת ממשיכה לעבוד גם אופליין.
- `save_calculation` (שמירת חישוב) דורש אישור מפורש של המשתמשת, והדבר נאכף בקוד ולא רק בהנחיה למודל.
- כתובות המייל של השותפים לא נשלחות למודל.
- זיהוי החריגות נעשה בכללים דטרמיניסטיים (`AnomalyDetector`), לא על ידי המודל.
- השיחות נשמרות בזיכרון השרת בלבד ולכן נמחקות באתחול. אין צורך במיגרציה חדשה.
- נקודות קצה: `GET api/agent/status`, `POST api/agent/messages`, `POST api/agent/approvals`, `DELETE api/agent/conversations/{id}`.
