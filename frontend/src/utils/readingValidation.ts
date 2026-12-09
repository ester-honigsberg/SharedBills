export type ReadingFormValues = {
  previousDate: string;
  currentDate: string;
  previousReading: string;
  currentReading: string;
  isMeterReplacement: boolean;
};

export const emptyReadingForm: ReadingFormValues = {
  previousDate: "",
  currentDate: "",
  previousReading: "",
  currentReading: "",
  isMeterReplacement: false,
};

/** בדיקות תקינות בצד הממשק. מחזירה הודעת שגיאה, או null כשהכול תקין. */
export function validateReading(values: ReadingFormValues): string | null {
  if (
    !values.previousDate ||
    !values.currentDate ||
    values.previousReading === "" ||
    values.currentReading === ""
  ) {
    return "יש למלא את כל השדות.";
  }

  const previous = Number(values.previousReading);
  const current = Number(values.currentReading);

  // שני התאריכים כלולים בתקופה, ולכן תקופה של יום אחד (אותו תאריך) תקינה
  if (values.currentDate < values.previousDate) {
    return "תאריך הסיום חייב להיות זהה לתאריך ההתחלה או מאוחר ממנו.";
  }

  if (
    !Number.isFinite(previous) ||
    !Number.isFinite(current) ||
    previous < 0 ||
    current < 0
  ) {
    return "ערכי הקריאות חייבים להיות מספרים חיוביים או אפס.";
  }

  if (current < previous) {
    return "הקריאה הנוכחית לא יכולה להיות קטנה מהקריאה הקודמת.";
  }

  return null;
}
