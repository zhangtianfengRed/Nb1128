"""Connected Priest bones and restrained two-beat animation authoring.

Art scale belongs only to SpriteVisual children. All joint/grip bones use unit
scale, so the staff never inherits the sleeve's texture scale or leaves the hand.
"""
import math

MODEL = None
FEEL_PERIOD = .6666667
FEEL_SCALES = [1.0, 1.008, .995, 1.004]
FEEL_X = [0, .0007, -.0005, .0002]


def configure(parts, rectangles, scales, pivots):
    global MODEL
    nodes = {}
    def add(name, parent, position=(0, 0, 0), scale=1, part=None):
        nodes[name] = {'parent': parent, 'position': list(position), 'scale': scale, 'part': part}
    add('Rig', None)
    add('BodyFeel', 'Rig')
    add('Body', 'BodyFeel')
    add('Torso', 'Body', (0, .005, 0), scales['Torso'], 'Torso')
    add('Neck', 'Body', (0, .285, 0))
    add('Head', 'Neck', scale=scales['Head'], part='Head')
    # Static sockets bury the sleeve's pointed upper root INTO the robe's round
    # shoulder. Animated joints have zero local offset; rest placement remains
    # editable without position keys overwriting the user's socket adjustment.
    add('ShoulderSocketLeft', 'Body', (-.078, .255, 0))
    nodes['ShoulderSocketLeft']['staticBind'] = True
    add('ShoulderLeft', 'ShoulderSocketLeft')
    add('ArmLeft', 'ShoulderLeft', scale=scales['ArmLeft'], part='ArmLeft')
    add('ShoulderSocketRight', 'Body', (.086, .278, 0))
    nodes['ShoulderSocketRight']['staticBind'] = True
    add('ShoulderRight', 'ShoulderSocketRight')
    add('ArmRight', 'ShoulderRight', scale=scales['ArmRight'], part='ArmRight')
    x, y, width, height = rectangles['ArmRight']
    # Actual hand center on approved atlas. Convert through the sleeve sprite's
    # pivot and pixel scale; this same point is structurally the staff grip.
    hand_pixel = (1463, 292)
    px, py = pivots['ArmRight']
    hand = ((hand_pixel[0] - x - px * width) * scales['ArmRight'] / 1024,
            ((1024 - hand_pixel[1]) - y - py * height) * scales['ArmRight'] / 1024, 0)
    add('HandGrip', 'ShoulderRight', hand)
    add('Staff', 'HandGrip')
    add('StaffVisual', 'Staff', scale=scales['Staff'], part='Staff')
    # Crook/gem center measured from atlas, follows the same staff transform.
    x, y, width, height = rectangles['Staff']
    px, py = pivots['Staff']
    tip = ((984 - x - px * width) * scales['Staff'] / 1024,
           ((1024 - 592) - y - py * height) * scales['Staff'] / 1024, 0)
    add('StaffTip', 'Staff', tip)
    add('HealSigil', 'StaffTip', scale=0, part='HealSigil')
    add('FootLeft', 'Rig', (-.055, -.065, 0))
    add('FootLeftVisual', 'FootLeft', scale=scales['FootLeft'], part='FootLeft')
    add('FootRight', 'Rig', (.055, -.065, 0))
    add('FootRightVisual', 'FootRight', scale=scales['FootRight'], part='FootRight')
    nodes['ShoulderLeft']['angle'] = -20
    nodes['ShoulderRight']['angle'] = 15
    nodes['Staff']['angle'] = -25
    paths = {}
    for name, node in nodes.items():
        paths[name] = (paths[node['parent']] + '/' + name) if node['parent'] else name
    MODEL = {'nodes': nodes, 'paths': paths, 'handPixel': list(hand_pixel), 'floor': -.065,
             'rectangles': rectangles, 'scales': scales, 'pivots': pivots}
    return MODEL


def smooth(x):
    x = max(0, min(1, x))
    return x * x * (3 - 2 * x)


def envelope(t, keys):
    for (a, av), (b, bv) in zip(keys, keys[1:]):
        if t <= b:
            return av + (bv - av) * smooth((t - a) / (b - a))
    return keys[-1][1]


def world(state):
    output = {}
    for name, node in MODEL['nodes'].items():
        local = state[name]
        parent = output.get(node['parent'], {'position': (0, 0), 'angle': 0, 'scale': 1})
        angle = math.radians(parent['angle'])
        c, s = math.cos(angle), math.sin(angle)
        x, y, _ = local['position']
        scale = parent['scale']
        output[name] = {'position': (parent['position'][0] + scale * (c * x - s * y), parent['position'][1] + scale * (s * x + c * y)),
                        'angle': parent['angle'] + local['angle'], 'scale': scale * local['scale']}
    return output


def lowest_geometry(state):
    transforms = world(state)
    lowest = float('inf')
    for name, node in MODEL['nodes'].items():
        part = node['part']
        if not part or part == 'HealSigil':
            continue
        transform = transforms[name]
        _, _, width, height = MODEL['rectangles'][part]
        px, py = MODEL['pivots'][part]
        angle = math.radians(transform['angle'])
        c, s = math.cos(angle), math.sin(angle)
        for x in (-px * width, (1 - px) * width):
            for y in (-py * height, (1 - py) * height):
                lowest = min(lowest, transform['position'][1] + transform['scale'] / 1024 * (s * x + c * y))
    return lowest


def pose(action, t, length):
    state = {name: {'position': node['position'][:], 'angle': node.get('angle', 0), 'scale': node['scale'], 'alpha': 0 if node['part'] == 'HealSigil' else 1}
             for name, node in MODEL['nodes'].items()}
    if action == 'Idle':
        phase = 2 * math.pi * t / length
        state['Body']['position'][1] = .002 * (1 - math.cos(phase)) * .5
        state['Neck']['angle'] = .6 * math.sin(phase)
    elif action in ('Run', 'Walk'):
        u = t / length
        running = action == 'Run'
        # Native reference: two compression/rebound beats per .6666667s cycle.
        # Keep the robe hem connected to the boot uppers instead of copying the
        # .077-unit original frame-sprite bounce onto a rigid cut-out robe.
        state['Body']['position'][1] = (.009 if running else .0025) * math.sin(2 * math.pi * u) ** 2
        state['Body']['angle'] = -1.2 if running else -.4
        for name, phase in [('FootLeft', u), ('FootRight', u + .5)]:
            phase %= 1
            stride = .043 if running else .027
            if phase <= .6:
                dx = stride * (.5 - phase / .6)
                lift = 0
            else:
                swing = (phase - .6) / .4
                dx = stride * (-.5 + smooth(swing))
                lift = (.020 if running else .011) * math.sin(math.pi * swing)
            state[name]['position'][0] += dx
            state[name]['position'][1] += lift
        state['ShoulderLeft']['angle'] = -20 + (4 if running else 2) * math.sin(2 * math.pi * u)
        right = 15 - (3 if running else 1.5) * math.sin(2 * math.pi * u)
        state['ShoulderRight']['angle'] = right
        state['Staff']['angle'] = -right - 10 + (1.5 if running else .5) * math.sin(2 * math.pi * u)
    elif action in ('Cast', 'Heal'):
        if action == 'Cast':
            right = envelope(t, [(0, 15), (.16, 10), (.40, 60), (.48, 70), (.50, 65), (.54, 60), (.80, 15)])
            release_weight = envelope(t, [(0, 0), (.16, .10), (.40, .85), (.50, 1), (.54, .9), (.80, 0)])
        else:
            right = envelope(t, [(0, 65), (.04, 60), (.12, 45), (.3, 15)])
            release_weight = envelope(t, [(0, 1), (.04, .9), (.12, .55), (.3, 0)])
            pulse = envelope(t, [(0, 0), (.055, 1), (.13, .65), (.3, 0)])
            state['HealSigil']['scale'] = MODEL['scales']['HealSigil'] * pulse
            state['HealSigil']['alpha'] = pulse
        state['ShoulderRight']['angle'] = right
        # Rotation compensation changes orientation only; both local grip origins
        # remain the SAME structural point at every interpolated time.
        state['Staff']['angle'] = -right - 10 - 5 * release_weight
        state['ShoulderLeft']['angle'] = -20 - 45 * release_weight
        state['Body']['angle'] = 1.2 * release_weight
        state['Body']['position'][1] = .006 * release_weight
        state['Neck']['angle'] = -.8 * release_weight
    elif action == 'Hit':
        weight = envelope(t, [(0, 0), (.065, 1), (.12, .55), (.3, 0)])
        state['Body']['angle'] = 5 * weight
        state['Body']['position'][0] = -.010 * weight
        state['ShoulderLeft']['angle'] = -20 - 6 * weight
        state['ShoulderRight']['angle'] = 15 + 5 * weight
        state['Staff']['angle'] = -state['ShoulderRight']['angle'] - 10
    elif action == 'Death':
        state['Rig']['angle'] = envelope(t, [(0, 0), (.065, 4), (.16, -22), (.35, -78), (.48, -88), (.8, -88)])
        state['Body']['angle'] = 0
        state['Rig']['position'][0] = envelope(t, [(0, 0), (.16, -.012), (.48, .035), (.8, .035)])
        # The landing correction is authored into the Rig position curve, not a
        # runtime physics helper; it keeps the full opaque silhouette above floor.
        state['Rig']['position'][1] += max(0, MODEL['floor'] - lowest_geometry(state))
        for name, node in MODEL['nodes'].items():
            if node['part']:
                state[name]['alpha'] = 0 if node['part'] == 'HealSigil' else envelope(t, [(0, 1), (.48, 1), (.8, 0)])
    return state


def feel_pose(action, t):
    # Native sprite poses change ~6 times/second; this is a shared cutout-cluster
    # approximation, not material noise or per-limb random movement.
    if action == 'Death' or (action == 'Hit' and t >= .25):
        return {'position': [0, 0, 0], 'rotation': [0, 0, 0, 1], 'scale': [1, 1, 1]}
    phase = (t + (.5 if action == 'Heal' else 0)) % FEEL_PERIOD
    index = 0 if phase >= .65 else min(3, int((phase + 1e-9) / (1 / 6)))
    return {'position': [FEEL_X[index], 0, 0], 'rotation': [0, 0, 0, 1], 'scale': [FEEL_SCALES[index]] * 3}


def feel_keyframes(action, length):
    offset = .5 if action == 'Heal' else 0
    times = {0., length}
    for cycle in range(-1, 4):
        for change in (0, 1/6, 1/3, .5, .65):
            t=cycle*FEEL_PERIOD + change - offset
            if 0<t<length:times.add(t)
    if action == 'Hit':times.add(.25)
    if action == 'Death':times={0.,length}
    return [(t, feel_pose(action, t))for t in sorted(times)]


def keyframes(action, length):
    # Dense authored keys plus exact release/settle times. Final QA reads the
    # serialized curves and Hermite-interpolates BETWEEN these keys independently.
    times = {length * n / 24 for n in range(25)}
    specials = {'Cast': [.16, .40, .48, .50, .54], 'Heal': [.04, .055, .12, .13], 'Hit': [.065, .12], 'Death': [.065, .16, .35, .48]}
    times.update(specials.get(action, []))
    return [(t, pose(action, t, length)) for t in sorted(times)]
