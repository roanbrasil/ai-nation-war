"""Acrescenta o halo dos olhos ao metal: brilho.py <entrada.png> <saida.png>"""
import sys, numpy as np
from PIL import Image, ImageFilter
im = Image.open(sys.argv[1]).convert('RGBA'); a = np.asarray(im).astype(float)/255; rgb, al = a[..., :3], a[..., 3:]; w = im.width
H, W = al.shape[:2]; sat = rgb.max(2)-rgb.min(2); m = ((sat > .62) & (rgb.max(2) > .93)).astype(float); ys = np.nonzero(al[..., 0] > .5)[0]; lim = ys.min()+(ys.max()-ys.min())*(.45 if H > W*1.15 else .8); m[int(lim):] = 0 # só os olhos, não as letras vermelhas
if W > H*1.5: m[:, int(W*.36):] = 0
luz = np.zeros_like(rgb)
for r, f in ((.006, .5), (.02, .55), (.055, .6)):
    for c in range(3): luz[..., c] += np.asarray(Image.fromarray((rgb[..., c]*m*255).astype('uint8')).filter(ImageFilter.GaussianBlur(w*r))).astype(float)/255*f
pre = rgb*al; cor = 1-(1-pre)*(1-np.clip(luz, 0, 1)); al2 = np.maximum(al, np.clip(luz.max(2, keepdims=True), 0, 1)); out = np.where(al2 > 0, cor/np.maximum(al2, 1e-4), 0)
Image.fromarray((np.clip(np.concatenate([out, al2], 2), 0, 1)*255).astype('uint8')).save(sys.argv[2])
