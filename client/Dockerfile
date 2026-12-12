# בניית ה-client בשני שלבים: בונים את Angular באימג' של Node, ומגישים את הקבצים הסטטיים מ-nginx (D-37).

# שלב 1: build
FROM node:24-slim AS build
WORKDIR /app

# קודם רק קובצי החבילות, כדי ששכבת ההתקנה תישמר במטמון כשמשנים רק קוד.
# תעודת נטפרי (O-11): בבנייה מקומית היא מגיעה כ-secret, ו-Node מוסיף אותה לתעודות המוכרות.
# בבנייה בענן אין secret, וההתקנה רגילה. בדיקת התעודות לא מכובה בשום מצב.
COPY package.json package-lock.json ./
RUN --mount=type=secret,id=netfree_ca,required=false \
    if [ -s /run/secrets/netfree_ca ]; then export NODE_EXTRA_CA_CERTS=/run/secrets/netfree_ca; fi \
    && npm ci

COPY . .
# ברירת המחדל היא הענן (D-133): Cloud Build בונה את ה-Dockerfile בלי פרמטרים.
# "production,cloud" משלב את שתי התצורות: האופטימיזציות של production, ועוד כתובת ה-server בענן.
# ב-docker compose מעבירים NG_CONFIGURATION=production, וכך ה-client המקומי פונה ל-server המקומי.
ARG NG_CONFIGURATION=production,cloud
RUN npx ng build --configuration $NG_CONFIGURATION

# שלב 2: הגשה. האימג' הסופי מכיל רק nginx והקבצים הבנויים, בלי Node ובלי node_modules
FROM nginx:stable-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/client/browser /usr/share/nginx/html
EXPOSE 80
