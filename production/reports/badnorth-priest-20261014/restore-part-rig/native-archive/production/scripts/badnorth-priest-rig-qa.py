"""Native final-YAML QA entry point; prior split-limb implementation is historical."""
import importlib.util
from pathlib import Path
S=importlib.util.spec_from_file_location('nativeqa',Path(__file__).with_name('badnorth-priest-native-qa.py'))
Q=importlib.util.module_from_spec(S);S.loader.exec_module(Q)
Rig=Q.Rig
run=Q.run
if __name__=='__main__':
    import argparse
    p=argparse.ArgumentParser();p.add_argument('--no-render',action='store_true');a=p.parse_args();run(not a.no_render)
