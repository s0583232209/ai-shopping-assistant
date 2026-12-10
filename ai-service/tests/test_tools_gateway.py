# בדיקות ToolsGateway בלי רשת: MockTransport מחליף את ה-server בפונקציה שמחזירה תשובה (SPEC §5.6, D-121).

import json

import httpx2
import pytest

from app.config import get_settings
from app.log_setup import request_id_var
from app.tools_gateway import ToolResult, ToolsGateway, ToolSystemError
from tests.conftest import TEST_INTERNAL_KEY

SCHEMAS = {"tools": [{"name": "search_products", "description": "d", "input_schema": {"type": "object"}}]}
FACETS = {"categories": ["נעלי ספורט"], "audiences": ["נשים"], "colors": ["לבן"], "sizes": ["38"]}


class FakeServer:
    """ה-"server" של הבדיקה: מחזיר תשובה לפי הנתיב, ושומר כל בקשה שקיבל."""

    def __init__(self, routes: dict[str, httpx2.Response | Exception]):
        self.routes = routes
        self.requests: list[httpx2.Request] = []

    def handle(self, request: httpx2.Request) -> httpx2.Response:
        self.requests.append(request)
        # נתיב שלא הוגדר בבדיקה מחזיר 404, כמו ב-server האמיתי
        answer = self.routes.get(request.url.path, httpx2.Response(404))
        if isinstance(answer, Exception):
            raise answer
        return answer


def make_gateway(routes: dict) -> tuple[ToolsGateway, FakeServer]:
    server = FakeServer(routes)
    http = httpx2.AsyncClient(
        transport=httpx2.MockTransport(server.handle), base_url="http://backend.test"
    )
    return ToolsGateway(get_settings(), http=http), server


@pytest.mark.anyio
async def test_call_200_returns_content_without_error():
    gateway, _ = make_gateway({"/tools/search_products": httpx2.Response(200, json={"matches": []})})

    result = await gateway.call("search_products", {"color": "לבן"})

    assert result == ToolResult(content={"matches": []}, is_error=False)


@pytest.mark.anyio
async def test_call_400_returns_body_as_error_for_the_model():
    problem = {"title": "Invalid value", "detail": "color 'ורוד' is not valid"}
    gateway, _ = make_gateway({"/tools/search_products": httpx2.Response(400, json=problem)})

    result = await gateway.call("search_products", {"color": "ורוד"})

    assert result == ToolResult(content=problem, is_error=True)


@pytest.mark.anyio
async def test_call_sends_input_as_json_body():
    gateway, server = make_gateway({"/tools/search_products": httpx2.Response(200, json={})})

    await gateway.call("search_products", {"color": "לבן", "maxPrice": 300})

    request = server.requests[0]
    assert request.method == "POST"
    assert json.loads(request.content) == {"color": "לבן", "maxPrice": 300}


@pytest.mark.anyio
async def test_both_headers_are_sent():
    gateway, server = make_gateway({"/tools/facets": httpx2.Response(200, json=FACETS)})
    token = request_id_var.set("req-abc")
    try:
        await gateway.get_facets()
    finally:
        request_id_var.reset(token)

    headers = server.requests[0].headers
    assert headers["X-Internal-Key"] == TEST_INTERNAL_KEY
    assert headers["X-Request-Id"] == "req-abc"


@pytest.mark.anyio
async def test_schemas_are_fetched_once():
    gateway, server = make_gateway({"/tools/schema": httpx2.Response(200, json=SCHEMAS)})

    first = await gateway.get_schemas()
    second = await gateway.get_schemas()

    assert first == SCHEMAS["tools"]
    assert second == first
    assert len(server.requests) == 1


@pytest.mark.anyio
async def test_schemas_are_fetched_again_after_a_failure():
    # רק הצלחה נשמרת. אחרי כשל, הבקשה הבאה מנסה שוב.
    gateway, server = make_gateway({"/tools/schema": httpx2.Response(500)})
    with pytest.raises(ToolSystemError):
        await gateway.get_schemas()

    server.routes["/tools/schema"] = httpx2.Response(200, json=SCHEMAS)
    assert await gateway.get_schemas() == SCHEMAS["tools"]
    assert len(server.requests) == 2


@pytest.mark.anyio
async def test_facets_are_fetched_every_time():
    gateway, server = make_gateway({"/tools/facets": httpx2.Response(200, json=FACETS)})

    assert await gateway.get_facets() == FACETS
    await gateway.get_facets()

    assert len(server.requests) == 2


@pytest.mark.anyio
@pytest.mark.parametrize("status", [401, 404, 500, 503])
async def test_call_system_status_raises(status):
    gateway, _ = make_gateway({"/tools/search_products": httpx2.Response(status)})

    with pytest.raises(ToolSystemError):
        await gateway.call("search_products", {})


@pytest.mark.anyio
@pytest.mark.parametrize(
    "error", [httpx2.ReadTimeout("timed out"), httpx2.ConnectError("connection refused")]
)
async def test_call_timeout_or_network_error_raises(error):
    gateway, _ = make_gateway({"/tools/search_products": error})

    with pytest.raises(ToolSystemError):
        await gateway.call("search_products", {})


@pytest.mark.anyio
@pytest.mark.parametrize("status", [400, 401, 500])
async def test_facets_non_200_raises(status):
    # ל-facets אין קלט של המודל, ולכן גם 400 הוא תקלת מערכת
    gateway, _ = make_gateway({"/tools/facets": httpx2.Response(status, json={})})

    with pytest.raises(ToolSystemError):
        await gateway.get_facets()


@pytest.mark.anyio
async def test_body_that_is_not_json_raises():
    gateway, _ = make_gateway({"/tools/search_products": httpx2.Response(200, text="<html>")})

    with pytest.raises(ToolSystemError):
        await gateway.call("search_products", {})


@pytest.mark.anyio
async def test_tool_name_from_model_cannot_leave_tools_path():
    # שם שהמודל המציא מקודד, ולכן נשאר מקטע אחד תחת /tools/
    gateway, server = make_gateway({})

    with pytest.raises(ToolSystemError):
        await gateway.call("../api/chat", {})

    assert server.requests[0].url.raw_path == b"/tools/..%2Fapi%2Fchat"
