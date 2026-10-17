"""Offline port of #9's CONTACT_GAP test, in registered sprite coordinates.

Source: 82a314f, Assets/Editor/Quality/ShadowContact/ShadowContactAnalyzer.cs
(AnalyzeContact / RecordGap / FindContactAlpha). No Unity or renderer execution.
Only the contact part is ported; spill and contrast are outside this check.
"""
from __future__ import annotations

import numpy as np

from .data import rgba


def contact_gaps(obj, shadow, band_px=6, max_gap_px=4, max_bottom_jump_px=10):
    """Measure contiguous gaps, using #9's alpha 128/23 and downward band.

    Matrices allow different shadow dimensions and pivots. Lowest 18% of visible
    height selects the ground base, avoiding unsupported branches and roof eaves.
    Pixel thresholds refer to the source sprite, independent of render zoom.
    """
    if not (obj.get('sprite') and obj.get('matrix') and shadow.get('asset') and shadow.get('matrix')):
        return None
    alpha = rgba(obj['sprite'])[:, :, 3]
    silhouette = alpha >= 128
    xs = np.flatnonzero(silhouette.any(axis=0))
    if not len(xs):
        return {'method': 'ShadowContact #9 contact subset', 'status': 'UNMEASURABLE',
                'reason': 'no silhouette at alpha 128/255'}
    ys = alpha.shape[0] - 1 - np.argmax(silhouette[::-1, xs], axis=0)
    top = int(np.flatnonzero(silhouette.any(axis=1))[0])
    selected = ys >= ys.max() - .18 * (ys.max() - top + 1)
    for start, end in obj.get('contact_ignore_x', []):
        selected &= (xs < start) | (xs > end)
    xs, ys = xs[selected], ys[selected]
    if not len(xs):
        return {'method': 'ShadowContact #9 contact subset', 'status': 'UNMEASURABLE',
                'reason': 'no base columns after ignored ranges'}
    # PNG Y-down -> world -> shadow PNG, including the first pixel at the bottom.
    matrix = np.linalg.inv(np.asarray(shadow['matrix'])) @ np.asarray(obj['matrix'])
    coords = np.stack(np.broadcast_arrays(xs[:, None] + .5,
                      ys[:, None] + .5 + np.arange(band_px + 1), 1.), axis=-1) @ matrix.T
    xy = np.floor(coords[:, :, :2]).astype(int)
    sa = rgba(shadow['asset'])[:, :, 3]
    x, y = xy[:, :, 0], xy[:, :, 1]
    inside = (x >= 0) & (y >= 0) & (x < sa.shape[1]) & (y < sa.shape[0])
    samples = np.zeros(inside.shape, dtype=float)
    samples[inside] = sa[y[inside], x[inside]] * float(shadow.get('tint', [1, 1, 1, 1])[3])
    covered = (samples >= 23).any(axis=1)
    gaps = []
    run = []

    def flush():
        if len(run) > max_gap_px:
            indices = np.asarray(run)
            gaps.append({'x_from': int(xs[indices[0]]), 'x_to': int(xs[indices[-1]]),
                         'bottom_y_min': int(ys[indices].min()), 'bottom_y_max': int(ys[indices].max()),
                         'columns': len(run)})
        run.clear()

    for i in range(len(xs)):
        if i and (xs[i] != xs[i - 1] + 1 or abs(int(ys[i]) - int(ys[i - 1])) > max_bottom_jump_px):
            flush()
        if covered[i]:
            flush()
        else:
            run.append(i)
    flush()
    return {'method': 'ShadowContact #9 contact subset; base lowest 18%; source pixels',
            'status': 'MEASURED', 'coverage': float(covered.mean()), 'columns': len(xs),
            'gaps': gaps, 'sprite_alpha': 128, 'shadow_alpha': 23, 'band_px': band_px,
            'max_gap_px': max_gap_px, 'max_bottom_jump_px': max_bottom_jump_px}
