"""Read-only source ownership checks. Does not compile or launch Unity."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[4]
fight = root / 'Client/Assets/Src/Game/Modules/Fight'
top = (fight / 'View/Fight/FightViewTop.cs').read_text(encoding='utf-8-sig')
panel = (fight / 'FightPanel.cs').read_text(encoding='utf-8-sig')
view = (fight / 'FightView.cs').read_text(encoding='utf-8-sig')
bg = (fight / 'Scene/Bg/FightBgCenter.cs').read_text(encoding='utf-8-sig')

def method(source, name):
    match = re.search(r'\b(?:void|bool) ' + name + r'\([^)]*\)\s*\{', source)
    assert match, name
    depth, index = 1, match.end()
    while depth:
        depth += (source[index] == '{') - (source[index] == '}')
        index += 1
    return source[match.end():index - 1]

for name in ('Hide', 'OnDisable', 'OnDestroy', 'OnStopArrange', 'OnStopAttack', 'OnEndFight'):
    assert 'StopOwnedTimers();' in method(top, name), name
for name in ('OnStartArrange', 'OnStartAttack'):
    body = method(top, name)
    assert body.index('StopOwnedTimers();') < body.index('timerOwner = TimeManager.Instance;')
    assert 'timerOwner.Loop(1, this.time, this.OnChangeTime);' in body
assert 'TimeManager.Instance.RemoveLoop' not in top
cleanup = method(top, 'StopOwnedTimers')
assert 'while (timerOwner.RemoveLoop(this.OnChangeTime))' in cleanup
assert 'while (timerOwner.RemoveLoop(this.TryShowImpatientEmote))' in cleanup
tick = method(top, 'OnChangeTime')
assert tick.index('!this || !this.isShow || !this.isActiveAndEnabled') < tick.index('FightMgr.Instance.OnStopArrange();')
assert 'FightMgr.Instance.OnStopArrange();' in tick and 'FightMgr.Instance.OnStopAttack();' in tick

subscribe = method(panel, 'Show')
assert 'if (!this.view || !this.scene)' in subscribe
assert subscribe.index('this.Dispose();') < subscribe.index('this.Init();') < subscribe.index('base.Show();')
release = method(panel, 'RemoveOwnedCallbacks')
events = set(re.findall(r'(?:eventOwner|uiEventOwner)\.(\w+) \+=', subscribe))
removed = set(re.findall(r'(?:eventOwner|uiEventOwner)\.(\w+) \-=', release))
assert len(events) == 9 and events == removed
for name in ('Hide', 'Dispose', 'OnViewDestroyed'):
    assert 'RemoveOwnedCallbacks();' in method(panel, name)
destroy = method(panel, 'OnViewDestroyed')
assert 'isShow = false;' in destroy and 'Hide(' not in destroy and 'TrackLevelResult' not in destroy
assert 'lifetimeView.Destroyed += OnViewDestroyed;' in method(panel, 'Init')
assert 'lifetimeView.Destroyed -= OnViewDestroyed;' in method(panel, 'Dispose')
assert 'callback?.Invoke();' in method(view, 'OnDestroy')
stop = method(panel, 'OnStopArrange')
assert 'if (!this.isShow) return;' in stop
assert 'if (sc != null) sc.OnStopArrange();' in stop
assert 'if (vw != null) vw.OnStopArrange();' in stop
assert 'Debug.LogError' in stop and 'scene is null' in stop and 'view is null' in stop
bgshow = method(bg, 'Show')
bgrelease = method(bg, 'RemoveOwnedEvents')
bgevents = set(re.findall(r'(?:effectEventOwner|cardEventOwner)\.(\w+) \+=', bgshow))
bgremoved = set(re.findall(r'(?:effectEventOwner|cardEventOwner)\.(\w+) \-=', bgrelease))
assert bgevents == bgremoved == {'FightStartEffect', 'StartNextCard'}
for name in ('Show', 'Hide', 'OnDestroy'):
    assert 'RemoveOwnedEvents();' in method(bg, name)
assert '.Instance' not in bgrelease and '.Hide(' not in method(bg, 'OnDestroy')
for name in ('OnStartNextCard', 'OnStartEffect'):
    assert '!this || !this.isShow || !this.isActiveAndEnabled' in method(bg, name)
print('PASS: timer lifetime/phase deduplication, 9 event pairs, view destruction and Dispose ownership, active countdown transitions and diagnostics preserved. Static only; Unity lifecycle/runtime not executed.')
print('PASS: board owns and releases 2 exact captured event pairs on Hide/direct destroy; late stale callbacks cannot access destroyed coroutine/view targets.')
