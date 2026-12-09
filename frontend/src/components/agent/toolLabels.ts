const labels: Record<string, string> = {
  list_partners: "בדק את רשימת השותפים",
  get_tariffs: "בדק את התעריפים",
  get_readings: "קרא קריאות מונה",
  get_calculations: "בדק חישובים שמורים",
  list_uncalculated_readings: "חיפש קריאות שטרם חושבו",
  detect_anomalies: "בדק חריגות בצריכה",
  preview_calculation: "חישב תצוגה מקדימה",
  save_calculation: "שמר חישוב",
};

export function toolLabel(tool: string): string {
  return labels[tool] ?? tool;
}
