"""Live MCP checks. Navigates UI only, never submits gameplay actions."""
import asyncio,base64,json,tomllib
from pathlib import Path
from mcp import Client,StdioServerParameters

async def check():
    cfg=tomllib.loads((Path.home()/".codex/config.toml").read_text(encoding="utf-8-sig"))["mcp_servers"]["xiuxian"]
    async with Client(StdioServerParameters(command=cfg["command"],args=cfg["args"])) as client:
        tools=[t.name for t in (await client.list_tools()).tools]
        print(len(tools),tools,flush=True)
        async def call(tool,**args):
            result=await client.call_tool(tool,args)
            if result.is_error:raise RuntimeError(str(result.content)[:300])
            for c in result.content:
                if c.type=='image':assert base64.b64decode(c.data).startswith(b'\x89PNG')
            print(tool,'ok',flush=True)
            return result.content[0].text
        orig=next(l.split()[2] for l in (await call('inspect_game')).splitlines() if l.startswith('选中 TabItem'))
        try:
            await call('game_windows')
            menu=json.loads(await call('game_menu'))
            assert len(menu)==17 and sum(map(len,menu.values()))==31
            assert '修为' in await call('character')
            assert '选中 TabItem 强化' in await call('game_page',page='扩容',section='强化')
            await call('game_page',page='扩容',section='说明')
            controls=json.loads(await call('controls',role='TabItem'))
            key=next(r['key'] for r in controls['items'] if r['name']=='背包')
            assert '选中 TabItem 背包' in await call('interact',key=key)
            stale=await client.call_tool('interact',{'key':key})
            assert stale.is_error and '匹配' in stale.content[0].text
            assert '刷新装备' in await call('equipment')
            await call('inventory')
            scan=json.loads(await call('inventory_scan'))
            assert 'items' in scan
            print('named items',len(scan['items']),flush=True)
            for n in ['金鳌岛','单修']:
                assert not json.loads(await call('activity',name=n))['sent']
            assert '市井' in await call('market')
            try:
                assert '大乘境' in await call('interact',key='#comboBox',action='options')
            finally:
                await call('interact',key='#comboBox',action='collapse')
            assert '饕餮' in await call('boss')
            assert '公告' in await call('daily')
            assert 'visible' in json.loads(await call('adventure'))
            wrong=await client.call_tool('adventure_choose',{'option':'A','expected_id':'invalid-id'})
            assert wrong.is_error and '目标事件' in wrong.content[0].text
        finally:
            await call('open_page',page=orig)
asyncio.run(check())
