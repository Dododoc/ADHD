"""Opt-in OpenVINO execution for the existing single-frame UniGaze networks."""
from pathlib import Path
import sys

import numpy as np
import torch


def load_openvino(folder):
    package_dir = Path(folder) / 'packages'
    if package_dir.is_dir():
        sys.path.insert(0, str(package_dir))
    import openvino
    return openvino


class Network:
    def __init__(self, core, xml, device, precision):
        self.core = core
        self.model = core.read_model(str(xml))
        self.device = device
        self.config = {'PERFORMANCE_HINT': 'LATENCY', 'INFERENCE_PRECISION_HINT': precision}
        if device.startswith('CPU'):
            self.config['INFERENCE_NUM_THREADS'] = 4
        self.shape = None
        self.compiled = None

    def run(self, tensor):
        array = np.ascontiguousarray(tensor.detach().cpu().numpy(), dtype=np.float32)
        if array.shape != self.shape:
            self.model.reshape(list(array.shape))
            self.compiled = self.core.compile_model(self.model, self.device, self.config)
            self.shape = array.shape
        result = self.compiled(array, share_inputs=True, share_outputs=False)
        return [torch.from_numpy(result[output]) for output in self.compiled.outputs]


class Detector(Network):
    def __call__(self, tensor):
        return self.run(tensor)


class Landmarks(Network):
    def __call__(self, tensor):
        return self.run(tensor)[0]


class Gaze(Network):
    def __call__(self, tensor):
        return {'pred_gaze': self.run(tensor)[0]}


def enable(adapter, folder, device='GPU', precision='f16', stages=('sfd', 'fan', 'gaze'),
           detector_width=None, fan_stacks=4):
    folder = Path(folder)
    ov = load_openvino(folder)
    core = ov.Core()
    if device not in core.available_devices:
        raise RuntimeError(f'OpenVINO device {device!r} unavailable: {core.available_devices}')
    core.set_property({'CACHE_DIR': str(folder / 'cache')})
    options = (device, precision)
    if 'sfd' in stages:
        adapter.fa.face_detector.face_detector = Detector(core, folder / 'ir' / 'sfd.xml', *options)
        if detector_width is not None:
            if detector_width < 128:
                raise ValueError('SFD detector width must be at least 128 pixels')
            original_detect = adapter.fa.face_detector.detect_from_image

            def detect_smaller(rgb):
                height, width = rgb.shape[:2]
                if width <= detector_width:
                    return original_detect(rgb)
                scaled_height = max(1, round(height * detector_width / width))
                small = adapter.cv2.resize(rgb, (detector_width, scaled_height),
                                           interpolation=adapter.cv2.INTER_AREA)
                boxes = original_detect(small)
                scale = np.asarray([width / detector_width, height / scaled_height] * 2)
                for box in boxes:
                    box[:4] *= scale
                return boxes

            adapter.fa.face_detector.detect_from_image = detect_smaller
    if 'fan' in stages:
        if fan_stacks not in (1, 2, 3, 4):
            raise ValueError('FAN depth must be 1, 2, 3, or 4')
        graph = 'fan' if fan_stacks == 4 else f'fan{fan_stacks}'
        adapter.fa.face_alignment_net = Landmarks(core, folder / 'ir' / (graph + '.xml'), *options)
    if 'gaze' in stages:
        adapter.model = Gaze(core, folder / 'ir' / 'gaze.xml', *options)
