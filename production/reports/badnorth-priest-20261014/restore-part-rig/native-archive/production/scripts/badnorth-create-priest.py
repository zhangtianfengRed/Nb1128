"""Rebuild native Priest assets without Unity or compilation (requires Pillow)."""
import importlib.util
import re
import uuid
from pathlib import Path
SPEC=importlib.util.spec_from_file_location('integration',Path(__file__).with_name('badnorth-integrate-prefabs.py'))
I=importlib.util.module_from_spec(SPEC); SPEC.loader.exec_module(I)
DEST=I.SOURCES/'Priest'
ACTIONS={'Idle':(.6666666,True),'Run':(.6666667,True),'Walk':(.6666667,True),'Cast':(.8,False),'Heal':(.3,False),'Hit':(.3,False),'Death':(.5833333,False)}

def guid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'numberBattle/authored/Priest/' + path.relative_to(DEST).as_posix()).hex


def save(path, text, importer='NativeFormatImporter'):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding='utf-8')
    main_id = 7400000 if path.suffix == '.anim' else 9100000 if path.suffix == '.controller' else 2100000 if path.suffix == '.mat' else 0
    meta = 'fileFormatVersion: 2\nguid: %s\n%s:\n  externalObjects: {}\n' % (guid(path), importer)
    if importer == 'NativeFormatImporter':
        meta += '  mainObjectFileID: %s\n' % main_id
    path.with_suffix(path.suffix + '.meta').write_text(meta + '  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')



def controller_asset():
    template = I.documents((I.SOURCES / 'English_SwordShield/Prefabs/English_SwordShield_Preview.controller').read_text(encoding='utf-8-sig'))
    state_template = next(doc for kind, doc in template.values() if kind == 1102)
    controller = next(doc for kind, doc in template.values() if kind == 91)
    controller = re.sub(r'^  m_Name: .*$', '  m_Name: Priest_Preview', controller, flags=re.M)
    controller = re.sub(r'm_StateMachine: \{fileID: -?\d+\}', 'm_StateMachine: {fileID: 11070000}', controller)
    state_machine = next(doc for kind, doc in template.values() if kind == 1107)
    state_machine = re.sub(r'^--- !u!1107 &-?\d+', '--- !u!1107 &11070000', state_machine)
    child_states = ''.join('  - serializedVersion: 1\n    m_State: {fileID: %s}\n    m_Position: {x: %s, y: %s, z: 0}\n' % (11020000 + n, 200 + n * 40, n * 60) for n in range(len(ACTIONS)))
    state_machine = re.sub(r'^  m_ChildStates:.*?(?=^  m_ChildStateMachines:)', '  m_ChildStates:\n' + child_states, state_machine, flags=re.M | re.S)
    state_machine = I.set_scalar(state_machine, 'm_DefaultState', '{fileID: 11020000}')
    states = []
    for n, action in enumerate(ACTIONS):
        state = re.sub(r'^--- !u!1102 &-?\d+', '--- !u!1102 &%s' % (11020000 + n), state_template)
        state = I.set_scalar(state, 'm_Name', 'Priest_' + action)
        state = I.set_scalar(state, 'm_Motion', '{fileID: 7400000, guid: %s, type: 2}' % guid(DEST / ('Animations/Priest_' + action + '.anim')))
        states.append(state)
    save(DEST / 'Prefabs/Priest_Preview.controller', I.HEADER + controller + state_machine + ''.join(states))



def main():
 import argparse
 argparse.ArgumentParser(description='Rebuild native whole-body Priest; split-part --atlas authoring is retired.').parse_args()
 spec=importlib.util.spec_from_file_location('native',Path(__file__).with_name('badnorth-priest-native.py'))
 native=importlib.util.module_from_spec(spec); spec.loader.exec_module(native); native.build()

if __name__=='__main__': main()
