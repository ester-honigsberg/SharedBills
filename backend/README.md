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

## שאל את בילס – העוזר החכם (AI Agent)
עוזר שיחה שמשתמש ב-Claude API (Tool Use) כדי לקרוא נתונים, לזהות חריגות ולהכין חישובים.

- הגדרה: ב-`appsettings.Local.json` מוסיפים `"Agent": { "ApiKey": "sk-ant-..." }`, או מגדירים משתנה סביבה `ANTHROPIC_API_KEY`. בלי מפתח – העוזר מוצג כלא מוגדר ושאר המערכת פועלת כרגיל.
- דורש אינטרנט. שאר המערכת ממשיכה לעבוד גם אופליין.
- `save_calculation` (שמירת חישוב) דורש אישור מפורש של המשתמש, והדבר נאכף בקוד ולא רק בהנחיה למודל.
- כתובות המייל של השותפים לא נשלחות למודל.
- זיהוי החריגות נעשה בכללים דטרמיניסטיים (`AnomalyDetector`), לא על ידי המודל.
- השיחות נשמרות בזיכרון השרת בלבד ולכן נמחקות באתחול. אין צורך במיגרציה חדשה.
- נקודות קצה: `GET api/agent/status`, `POST api/agent/messages`, `POST api/agent/approvals`, `DELETE api/agent/conversations/{id}`.

## פרטי בנק
שדה אופציונלי `BankDetails` אצל השותף הראשי, שמופיע בדוח לשותף שחושב (ועדיף על `Report:PaymentInstructions` מקובץ ההגדרות). כשהתפקיד עובר לשותף אחר, פרטי הבנק של הקודם נמחקים. הפרטים לא נשלחים למודל של העוזר החכם. הוספת השדה דורשת מיגרציה: `dotnet ef migrations add AddPartnerBankDetails` ואז `dotnet ef database update`.

## כניסה בסיסמה
כל בקשה ל-`/api` (מלבד `/api/auth/*`) דורשת אסימון כניסה תקף. הסיסמה נשמרת כ-hash (PBKDF2-SHA256) בטבלה `AuthSettings`, והאסימונים נשמרים בזיכרון השרת, ולכן אחרי הפעלה מחדש נדרשת כניסה מחדש.

- **בפעם הראשונה** המערכת מבקשת להגדיר סיסמה (לפחות 6 תווים). עד אז כל ה-API חסום.
- **ניסיונות כושלים:** אחרי 5 טעויות רצופות הכניסה ננעלת ל-30 שניות, וכל טעות נוספת מכפילה את הזמן (עד 15 דקות).
- **שכחתי סיסמה, בדואר אלקטרוני:** כשיש חיבור לשרת הדואר (ויש כתובת לשותף הראשי), נשלח אליו קוד בן 6 ספרות. הקוד תקף ל-15 דקות, חד-פעמי, ומתבטל אחרי 5 ניסיונות שגויים.
- **שכחתי סיסמה, מקומי (בלי אינטרנט):** ב-`appsettings.Local.json` מוסיפים `"Auth": { "ResetPassword": true }` ומפעילים מחדש את השרת. הסיסמה נמחקת והמערכת מבקשת להגדיר חדשה. מיד אחר כך יש להחזיר את ההגדרה ל-`false`.
- הגדרות: `Auth:MinPasswordLength`, `Auth:SessionHours` (ברירת מחדל 12 שעות של חוסר פעילות).
- הוספת הטבלה דורשת מיגרציה: `dotnet ef migrations add AddAuthSettings` ואז `dotnet ef database update`.
- **מגבלה:** בלי HTTPS הסיסמה עוברת גלויה ברשת. מתאים להרצה מקומית (localhost). בגישה ממחשבים אחרים יש להוסיף HTTPS.
