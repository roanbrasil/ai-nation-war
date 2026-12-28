# Folha de prévia: junta ícones grandes. folha.py saida.png nomes...
import sys; from PIL import Image
D=sys.argv[1]; ns=sys.argv[3:]; c=min(5,len(ns)); im=[Image.open(f'{D}/{n}.png').convert('RGBA') for n in ns]; w=im[0].size[0]; o=Image.new('RGB',(w*c,w*((len(ns)+c-1)//c)),(92,104,112))
for i,x in enumerate(im): o.paste(x,(i%c*w,i//c*w),x)
o.save(sys.argv[2])
