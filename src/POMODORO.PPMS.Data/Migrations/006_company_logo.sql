-- Migration 006: Add portable 300x300 Company Logo (PNG Base64) to CompanyInfo

ALTER TABLE CompanyInfo ADD COLUMN LogoBase64 TEXT;
