# External inference code and models

The inference subset of [UniGaze by Jiawei Qin, Xucong Zhang and Yusuke Sugano](https://github.com/ut-vision/UniGaze)
is included under `vendor/UniGaze`. Its ModelGo Attribution-NonCommercial-ResponsibleAI 2.0 licenses
are preserved at `vendor/UniGaze/LICENSE.txt` and `vendor/UniGaze/unigaze_easy/LICENSE`.
This is the project's existing local inference snapshot, including its compatibility adaptations;
it is not claimed to be an unmodified upstream checkout. Preserved and distributed on 2026-12-20.
Upstream revision metadata was not present in the local snapshot. The adapters, workers and
calibration modules outside vendor are the existing project integration, preserved without
changes to inference or calibration decisions.

`unigaze_easy/src/unigaze/models/mae.py` derives from Meta's MAE implementation;
the original copyright header is preserved. Its Attribution-NonCommercial 4.0 license is
included in `MAE-LICENSE.txt`: https://github.com/facebookresearch/mae.

`gazelib/gaze/normalize.py` retains its Attribution-NonCommercial-ShareAlike 4.0 notice
and attribution to Xucong Zhang, Yusuke Sugano and Andreas Bulling,
*Revisiting Data Normalization for Appearance-Based Gaze Estimation*, ETRA 2018.
License: https://creativecommons.org/licenses/by-nc-sa/4.0/ .

Weights are downloaded directly from their authors, never uploaded to this repository:

* UniGaze B16: https://huggingface.co/UniGaze/UniGaze-models
  (ModelGo Attribution-NonCommercial-ResponsibleAI 2.0; pinned revision in downloads.json).
* FAN/S3FD: https://github.com/1adrianb/face-alignment ; original checkpoints from
  https://www.adrianbulat.com/downloads/python-fan/ . Retain and follow upstream model terms.
* CPython: https://www.python.org/ ; PSF license inside the downloaded archive.
* PyTorch/torchvision: https://pytorch.org/ ; installed from the official wheel index.
* Other packages: PyPI distributions, with their own license metadata included by pip.

The UniGaze and MAE noncommercial restrictions continue to apply. This deployment does
not grant commercial rights. Commercial exhibition use needs appropriate permission
from the respective rights holders. No test videos, user photos, recordings, personal
calibration files, certificates, packaged interpreter or generated OpenVINO weights are included.
