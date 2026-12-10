# SharedBills – Frontend (React + Vite)

    npm install
    npm run dev

כתובת ה-API ניתנת לשינוי דרך `VITE_API_URL` (ראו `.env.example`).
הפונט (Heebo, אחד בכל המערכת) נארז עם האפליקציה, כך שהמערכת עובדת גם בלי אינטרנט.

## מבנה

    src/
      types.ts, api.ts          טיפוסים משותפים, ועטיפה אחת לקריאות ל-API
      utils/                    עיצוב תאריכים/מספרים, בדיקות תקינות לקריאות
      hooks/                    usePartners, useMeterReadings, useCalculations, useEmailOutbox (הלוגיקה והקריאות לשרת)
      components/
        ui/                     Button, Modal, Alert, Badge, Field, PageHeader, EmptyState
        layout/                 Sidebar
        dashboard/              Dashboard
        partners/               PartnersPage, PartnersTable, PartnerFormDialog
        readings/               PartnerDetails, ReadingsTable, ReadingFormDialog, DeleteReadingDialog
        emails/                 EmailsPage, EmailsTable, EmailPreviewDialog (תור המיילים)
        calculations/           CalculationDialog (תצוגה מקדימה, שמירה, דוח מייל), CalculationBreakdown
        settings/               UtilityTariffSettings
      styles/                   tokens (צבעים/צורות), base, layout, ui, pages

כל הצבעים והצורות מוגדרים פעם אחת ב-`styles/tokens.css`.
חשמל מסומן בענבר ומים בכחול (`data-utility` על האלמנט).

## שאל את בילס (עוזר חכם)
`components/agent/` (מסך השיחה, כרטיס אישור פעולה) ו-`hooks/useAgent.ts`. המסך בודק את `/agent/status` ומציג הודעה אם לא הוגדר מפתח בשרת.

## כניסה
`AuthGate` (components/auth) מציג את המערכת רק אחרי כניסה. האסימון נשמר ב-`authToken.ts` ונשלח אוטומטית על ידי `apiFetch`. תשובת 401 מנקה אותו ומחזירה למסך הכניסה.
