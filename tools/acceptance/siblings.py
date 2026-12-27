"""Makes the modules of the neighbouring tools importable: the meminfo parser of scan_stress and the text
metrics of ocr_benchmark. Import this module before them."""

import sys
from pathlib import Path

_TOOLS = Path(__file__).resolve().parent.parent

for _folder in ("scan_stress", "ocr_benchmark"):
    _path = str(_TOOLS / _folder)

    if _path not in sys.path:
        sys.path.append(_path)
