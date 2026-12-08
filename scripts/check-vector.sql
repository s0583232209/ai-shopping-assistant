-- בדיקת O-04: האם הטיפוס VECTOR והפונקציה VECTOR_DISTANCE זמינים ב-SQL Server 2025 Express.
-- יוצר מסד בדיקה זמני, מדרג שלוש שורות לפי מרחק cosine, ומוחק את המסד בסוף.
-- הרצה: ראו "פקודות" ב-CLAUDE.md.

SET NOCOUNT ON;

-- מוכיח על איזו מהדורה וגרסה רצה הבדיקה
SELECT SERVERPROPERTY('Edition') AS Edition,
       SERVERPROPERTY('ProductVersion') AS ProductVersion;
GO

IF DB_ID('VectorCheck') IS NOT NULL DROP DATABASE VectorCheck;
GO
CREATE DATABASE VectorCheck;
GO
USE VectorCheck;
GO

-- וקטור בממד 3, רק לבדיקה. בפרויקט הממד ייקבע לפי מודל ה-embeddings (O-05)
CREATE TABLE Items (
    Id        INT PRIMARY KEY,
    Name      NVARCHAR(50) NOT NULL,
    Embedding VECTOR(3) NOT NULL
);

INSERT INTO Items (Id, Name, Embedding) VALUES
    (1, N'close',  CAST('[1, 0, 0]'       AS VECTOR(3))),
    (2, N'middle', CAST('[0.7, 0.7, 0]'   AS VECTOR(3))),
    (3, N'far',    CAST('[0, 0, 1]'       AS VECTOR(3)));
GO

-- אותו דפוס שישמש בחיפוש (D-08): סינון ב-WHERE, ואחריו דירוג ב-ORDER BY VECTOR_DISTANCE.
-- הסדר הצפוי: close, ‏middle, ‏far
DECLARE @query VECTOR(3) = CAST('[1, 0.1, 0]' AS VECTOR(3));

SELECT Id, Name,
       VECTOR_DISTANCE('cosine', Embedding, @query) AS Distance
FROM Items
WHERE Id > 0
ORDER BY VECTOR_DISTANCE('cosine', Embedding, @query);
GO

USE master;
GO
DROP DATABASE VectorCheck;
GO
