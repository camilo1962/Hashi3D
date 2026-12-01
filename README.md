{\rtf1\ansi\ansicpg1252\cocoartf2639
\cocoatextscaling0\cocoaplatform0{\fonttbl\f0\fswiss\fcharset0 Helvetica;\f1\fnil\fcharset0 LucidaGrande;}
{\colortbl;\red255\green255\blue255;}
{\*\expandedcolortbl;;}
\paperw11900\paperh16840\margl1440\margr1440\vieww11520\viewh8400\viewkind0
\pard\tx566\tx1133\tx1700\tx2267\tx2834\tx3401\tx3968\tx4535\tx5102\tx5669\tx6236\tx6803\pardirnatural\partightenfactor0

\f0\fs24 \cf0 # Hashi 3D: Puentes\
\
**Hashi 3D** es un juego de l\'f3gica desarrollado en Unity, inspirado en el rompecabezas japon\'e9s Hashiwokakero. El objetivo es conectar todos los nodos mediante puentes, ahora en un tablero tridimensional.\
\
## C\'f3mo jugar\
\
Cada nodo muestra el n\'famero de puentes que debe tener:\
\
- Selecciona dos nodos alineados para conectarlos.\
- Entre dos nodos puede haber hasta dos puentes.\
- Los puentes no pueden atravesar otros nodos ni cruzarse con otros puentes.\
- Completa los n\'fameros de todos los nodos y conecta todo el tablero.\
\
El juego incluye un tutorial para aprender la mec\'e1nica.\
\
## Caracter\'edsticas\
\
- **Tres dificultades:** f\'e1cil, medio y dif\'edcil.\
- **Dos tama\'f1os de tablero:** normal y grande.\
- **Tableros con soluci\'f3n \'fanica:** el generador comprueba la soluci\'f3n antes de comenzar.\
- **Sistema de pistas:** 1 en f\'e1cil, 3 en medio y 5 en dif\'edcil. Las pistas pueden colocar puentes y se\'f1alar en rojo los incorrectos.\
- **Personalizaci\'f3n:** distintas formas y colores para los nodos, y colores para los puentes.\
- **R\'e9cords:** las cinco mejores marcas por dificultad y tama\'f1o de tablero.\
- **Dise\'f1ado para Android**, con orientaci\'f3n vertical y horizontal.\
- Fondos panor\'e1micos mediante skyboxes.\
\
Los r\'e9cords se guardan localmente en el dispositivo.\
\
## Controles\
\
### Android\
\
- Toca dos nodos para conectarlos.\
- Desliza un dedo para girar la c\'e1mara.\
- Usa dos dedos para acercar o alejar la vista.\
\
### Editor de Unity\
\
En la pesta\'f1a **Game** tambi\'e9n puedes seleccionar los nodos con el bot\'f3n izquierdo del rat\'f3n.\
\
## Abrir el proyecto\
\
### Requisitos\
\
- **Unity 2022.3.29f1**\
- Para compilar en Android: m\'f3dulo **Android Build Support** de Unity, junto con el SDK, NDK y OpenJDK correspondientes.\
\
### Pasos\
\
1. Clona el repositorio:\
\
   ```bash\
   git clone https://github.com/camilo1962/Hashi3D.git\
   ```\
\
2. Abre **Unity Hub** y a\'f1ade la carpeta descargada.\
3. Abre el proyecto con Unity 2022.3.29f1.\
4. Abre la escena `Assets/Scenes/NewStart.unity`.\
5. Pulsa **Play** para comenzar.\
\
## Compilar para Android\
\
1. En Unity, abre **File 
\f1 \uc0\u8594 
\f0  Build Settings**.\
2. Selecciona **Android** y pulsa **Switch Platform** si es necesario.\
3. Comprueba que las escenas del juego est\'e1n incluidas.\
4. Pulsa **Build** o **Build And Run**.\
\
## Autor\
\
Desarrollado por **Camilo Puertas Sanchez**.}