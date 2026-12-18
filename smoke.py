import asyncio, tomllib, base64
from pathlib import Path
from mcp import Client, StdioServerParameters

async def check():
    cfg=tomllib.loads((Path.home()/".codex/config.toml").read_text(encoding="utf-8-sig"))["mcp_servers"]["xiuxian"]
    async with Client(StdioServerParameters(command=cfg["command"],args=cfg["args"])) as client:
        tools=await client.list_tools()
        print([t.name for t in tools.tools])
        async def call(tool,**args):
            result=await client.call_tool(tool,args)
            assert not result.is_error, str(result.content)[:500]
            print(tool,"ok",[c.type for c in result.content])
            return result.content
        start=await call("inspect_game")
        assert base64.b64decode(start[1].data).startswith(b"\x89PNG")
        orig=next(line.split()[2] for line in start[0].text.splitlines() if line.startswith("选中 TabItem"))
        try:
            assert "修为" in (await call("character"))[0].text
            inv=await call("inventory",refresh=True)
            assert len(inv[0].text.splitlines())>1
            assert "选中 TabItem 人物" in (await call("choose",name="人物",role="TabItem"))[0].text
        finally:
            await call("open_page",page=orig)

asyncio.run(check())

