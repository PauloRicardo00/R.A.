# R.A. — Cardápio do RÖS

Projeto em realidade aumentada para Android, feito em Unity. O cardápio permite colocar Rolinhos, Coxinha, Petit Gâteau e Drink em uma superfície real e observar os modelos em 3D pela câmera do celular.

## Instalar no Android

1. Baixe o [APK com pratos fixos](https://raw.githubusercontent.com/PauloRicardo00/R.A./main/Builds/AR_Luminaria_PratosFixos.apk).
2. Abra o arquivo no celular e instale. O aparelho precisa ser compatível com ARCore. Permita o acesso à câmera ao abrir o aplicativo.
3. Abra o menu, escolha um item, mova o celular devagar apontando para uma mesa bem iluminada e toque na região onde quer colocar o modelo.

## Como funciona

No Android, o ARCore usa imagens da câmera e medições dos sensores do celular para estimar o movimento e detectar planos no ambiente. O Unity recebe essas informações pelo AR Foundation. Ao tocar na tela, o aplicativo procura uma interseção dentro de um plano horizontal em rastreamento e cria uma âncora nesse ponto. O item acompanha a âncora durante a sessão. Os gestos de arrastar, girar e redimensionar estão desativados na versão de apresentação.

Os modelos foram preparados no Blender com base nas referências do cardápio. A versão importada no Unity inclui os modelos, as texturas, os materiais e os prefabs usados na cena.

## Abrir e compilar no Unity

1. Clone ou baixe este repositório e adicione sua pasta ao Unity Hub.
2. Abra com **Unity 6.3 LTS (6000.3.25f1)**. Instale também os módulos **Android Build Support**, **Android SDK & NDK Tools** e **OpenJDK**.
3. Abra a cena [SampleScene](Assets/Scenes/SampleScene.unity) e confirme que **Android** está ativo em **File → Build Profiles**.
4. Use **Cardapio RA → Apresentacao → Gerar APK com pratos fixos**. A saída fica em **Builds/AR_Luminaria_PratosFixos.apk**.

O projeto usa URP, AR Foundation, ARCore XR Plugin e XR Interaction Toolkit. Os modelos, materiais, scripts e prefabs estão em [Assets/CardapioRA](Assets/CardapioRA).
