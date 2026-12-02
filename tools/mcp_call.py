"""Cliente mínimo del MCP de Unity (HTTP en 127.0.0.1:8080/mcp).

Uso:
  python tools/mcp_call.py list                      # herramientas disponibles
  python tools/mcp_call.py call <tool> '<json args>' # llamar una herramienta
"""
import json
import sys
import urllib.request

URL = "http://127.0.0.1:8080/mcp"
HDR = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"}


def post(payload, session=None):
    h = dict(HDR)
    if session:
        h["Mcp-Session-Id"] = session
    req = urllib.request.Request(URL, data=json.dumps(payload).encode(), headers=h, method="POST")
    with urllib.request.urlopen(req, timeout=600) as r:
        sid = r.headers.get("Mcp-Session-Id") or session
        body = r.read().decode("utf-8", "replace")
    msgs = []
    if body.lstrip().startswith("{"):
        msgs.append(json.loads(body))
    else:
        for line in body.splitlines():
            if line.startswith("data:"):
                try:
                    msgs.append(json.loads(line[5:].strip()))
                except json.JSONDecodeError:
                    pass
    return sid, msgs


def session():
    sid, _ = post({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {
        "protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "mm-cli", "version": "0.1"}}})
    post({"jsonrpc": "2.0", "method": "notifications/initialized"}, sid)
    return sid


def main():
    sid = session()
    if sys.argv[1] == "list":
        _, msgs = post({"jsonrpc": "2.0", "id": 2, "method": "tools/list"}, sid)
        for m in msgs:
            for t in m.get("result", {}).get("tools", []):
                desc = (t.get("description") or "").split("\n")[0][:110]
                print(f"{t['name']:32s} {desc}")
        return
    if sys.argv[1] == "schema":
        _, msgs = post({"jsonrpc": "2.0", "id": 2, "method": "tools/list"}, sid)
        for m in msgs:
            for t in m.get("result", {}).get("tools", []):
                if t["name"] == sys.argv[2]:
                    print(json.dumps(t.get("inputSchema"), indent=1)[:4000])
        return
    tool = sys.argv[2]
    args = {}
    for a in sys.argv[3:]:
        if a.startswith("{"):
            args.update(json.loads(a))
            continue
        k, _, v = a.partition("=")
        try:
            args[k] = json.loads(v)
        except json.JSONDecodeError:
            args[k] = v
    _, msgs = post({"jsonrpc": "2.0", "id": 3, "method": "tools/call", "params": {"name": tool, "arguments": args}}, sid)
    for m in msgs:
        if "result" in m:
            for c in m["result"].get("content", []):
                print(c.get("text", c)[:6000] if isinstance(c, dict) else c)
        else:
            print(json.dumps(m)[:3000])


if __name__ == "__main__":
    main()
