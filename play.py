from mcp import Client,StdioServerParameters
from pathlib import Path
import tomllib,asyncio,json,sys
async def run():
    cfg=tomllib.loads((Path.home()/".codex/config.toml").read_text(encoding="utf-8-sig"))["mcp_servers"]["xiuxian"]
    async with Client(StdioServerParameters(command=cfg["command"],args=cfg["args"])) as c:
        async def call(tool,**kw):
            r=await c.call_tool(tool,kw)
            if r.is_error:raise RuntimeError(r.content[0].text)
            return json.loads(r.content[0].text)
        for arg in sys.argv[1:]:
            name,choice=arg.split('=')
            d=await call('adventure',select=1)
            e=d['selected']
            print(e,flush=True)
            if name!=e['Name']:break
            print((await call('adventure_choose',expected_id=e['Id'],option=choice,all_same=True))['visible'],flush=True)
        print(await call('adventure',refresh=True))
asyncio.run(run())
