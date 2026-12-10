# בניית האימג' של ה-server (D-105): שלב בנייה עם ה-SDK, ושלב הרצה קטן עם aspnet בלבד.
# פרויקטי הבדיקות לא נכנסים לאימג'.

# ---------- שלב 1: בנייה ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# תעודת נטפרי (O-11): בבנייה מקומית docker compose מעביר אותה כ-secret, כדי ש-dotnet restore
# יוכל להוריד חבילות. בבנייה בענן אין secret, והשלב לא עושה כלום.
# בדיקת התעודות לא מכובה בשום מצב. רק מוסיפים תעודת שורש מוכרת.
RUN --mount=type=secret,id=netfree_ca,required=false \
    if [ -s /run/secrets/netfree_ca ]; then \
        cp /run/secrets/netfree_ca /usr/local/share/ca-certificates/netfree-ca.crt \
        && update-ca-certificates; \
    fi

WORKDIR /src

# קודם רק קובצי הפרויקט, ו-restore. כך שכבת החבילות נשמרת במטמון כשמשנים רק קוד.
COPY Shop.Domain/Shop.Domain.csproj Shop.Domain/
COPY Shop.Services/Shop.Services.csproj Shop.Services/
COPY Shop.Infrastructure/Shop.Infrastructure.csproj Shop.Infrastructure/
COPY Shop.Api/Shop.Api.csproj Shop.Api/
RUN dotnet restore Shop.Api/Shop.Api.csproj

# עכשיו הקוד עצמו, ופרסום של Shop.Api (הוא מושך איתו את שאר הפרויקטים)
COPY Shop.Domain/ Shop.Domain/
COPY Shop.Services/ Shop.Services/
COPY Shop.Infrastructure/ Shop.Infrastructure/
COPY Shop.Api/ Shop.Api/
RUN dotnet publish Shop.Api/Shop.Api.csproj -c Release -o /app/publish --no-restore

# ---------- שלב 2: הרצה ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0

# אותה תעודה גם כאן, לקריאות יוצאות בזמן ריצה (Cohere, מכרטיס 2.1)
RUN --mount=type=secret,id=netfree_ca,required=false \
    if [ -s /run/secrets/netfree_ca ]; then \
        cp /run/secrets/netfree_ca /usr/local/share/ca-certificates/netfree-ca.crt \
        && update-ca-certificates; \
    fi

WORKDIR /app
COPY --from=build /app/publish .

# ASP.NET Core מאזין בקונטיינר בפורט 8080 כברירת מחדל
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shop.Api.dll"]
