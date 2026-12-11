# בדיקות הקשר ה-TLS: האימות עצמו פעיל, ורק הבדיקה הקפדנית הוסרה (D-124).

import ssl

from app.tls import create_ssl_context


def test_certificate_chain_is_verified():
    assert create_ssl_context().verify_mode == ssl.CERT_REQUIRED


def test_hostname_is_checked():
    assert create_ssl_context().check_hostname is True


def test_strict_x509_check_is_removed():
    assert not create_ssl_context().verify_flags & ssl.VERIFY_X509_STRICT
