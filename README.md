# Hashi 3D: Puentes

**Hashi 3D** es un juego de lógica desarrollado en Unity, inspirado en el rompecabezas japonés Hashiwokakero. El objetivo es conectar todos los nodos mediante puentes en un tablero tridimensional.

## Cómo jugar

Cada nodo muestra el número de puentes que debe tener:

- Selecciona dos nodos alineados para conectarlos.
- Entre dos nodos puede haber hasta dos puentes.
- Los puentes no pueden atravesar otros nodos ni cruzarse con otros puentes.
- Completa los números de todos los nodos y conecta todo el tablero.

El juego incluye un tutorial para aprender la mecánica.

## Características

- **Tres dificultades:** fácil, medio y difícil.
- **Dos tamaños de tablero:** normal y grande.
- **Tableros con solución única:** el generador comprueba la solución antes de comenzar.
- **Pistas:** 1 en fácil, 3 en medio y 5 en difícil. Pueden colocar puentes y señalar en rojo los incorrectos.
- **Personalización:** formas y colores para los nodos, y colores para los puentes.
- **Récords:** las cinco mejores marcas por dificultad y tamaño de tablero.
- **Diseñado para Android**, con orientación vertical y horizontal.
- Fondos panorámicos mediante skyboxes.

Los récords se guardan localmente en el dispositivo.

## Controles

### Android

- Toca dos nodos para conectarlos.
- Desliza un dedo para girar la cámara.
- Usa dos dedos para acercar o alejar la vista.

### Editor de Unity

En la pestaña **Game** también puedes seleccionar los nodos con el botón izquierdo del ratón.

## Abrir el proyecto

### Requisitos

- **Unity 2022.3.29f1**.
- Para compilar en Android: **Android Build Support**, con el SDK, NDK y OpenJDK correspondientes.

### Pasos

1. Clona el repositorio: `git clone https://github.com/camilo1962/Hashi3D.git`
2. Abre **Unity Hub** y añade la carpeta descargada.
3. Abre el proyecto con Unity 2022.3.29f1.
4. Abre la escena `Assets/Scenes/NewStart.unity`.
5. Pulsa **Play** para comenzar.

## Compilar para Android

1. En Unity, abre **File → Build Settings**.
2. Selecciona **Android** y pulsa **Switch Platform** si es necesario.
3. Comprueba que las escenas del juego están incluidas.
4. Pulsa **Build** o **Build And Run**.

## Autor

Desarrollado por **Camilo Puertas Sanchez**.
