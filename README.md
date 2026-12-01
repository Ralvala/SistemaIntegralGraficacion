Sistema Integral de Graficación
Proyecto de la materia de Graficación del Tecnológico de Estudios Superiores de Ecatepec (TESE).
Aplicación de escritorio en C# (.NET 10, Windows Forms) que reúne en una sola ventana las técnicas de graficación vistas en el curso: conversión de colores, edición de imágenes 2D y 3D, curvas por interpolación, splines y Bézier, y animaciones en 2D y 3D. Se desarrolló con la metodología en cascada (análisis, diseño, implementación, pruebas y despliegue).
CARLOS ANTONIO PINDTER GOMEZ
202420720
20601
ISRAEL ISAAC GUTIÉRREZ VILLEGAS
2 de diciembre de 2026
Documentación
Memoria técnica (modelo en cascada): carpeta `docs/` → `Memoria\_Tecnica\_Sistema\_Integral\_Graficacion.docx`
Código fuente documentado: carpetas `Logica/` y `Modulos/`
Ejecutable: sección Releases del repositorio (archivo `.zip`)
Módulos
La ventana principal tiene una pestaña por apartado de la especificación.
1. Colores
Conversiones bidireccionales entre RGB, HEX, HSL y HSV.
Tabla comparativa con los cuatro modelos para el mismo color.
El valor HEX se muestra siempre en cada conversión.
2. Imágenes 2D
Operaciones: transparencia, redimensionamiento, recorte, volteo, rotación, brillo, contraste, escala de grises y tono.
Fractales: Mandelbrot, copo de nieve de Koch, triángulo de Sierpinski, esponja de Menger (vista 2D) y fractales de la naturaleza (árbol y helecho de Barnsley).
3. Imágenes 3D
Cubo con escalar, recortar, voltear, rotar y trasladar sobre los ejes X, Y o Z, con proyección en perspectiva.
4. Curvas
Bézier lineal, cuadrática y cúbica.
Interpolación de Lagrange y de Newton.
Splines lineal, cuadrática y cúbica.
5. Animación
Módulo	Descripción
Pac-Man TESE	El Alumno recolecta libros por el campus; 4 profesores con personalidades distintas; libro dorado (el Alumno crece y los profesores se ponen azules); mensaje «No Promovido» al ser capturado.
Fórmula 1	Carrera de 3 vueltas contra 3 rivales en pistas reales estilizadas (México, Monza y Mónaco).
Misión Orión	Recreación animada de la misión de 10 días (Artemis II) con línea de tiempo.
Bicicleta	Recorrido por un terreno irregular con efecto parallax.
Buscaminas TESE	Buscaminas con el logo institucional como mina.
Animación 3D	Sistema solar animado con cámara controlada por el mouse.
Requisitos
Windows 10 u 11.
Visual Studio con la carga de trabajo Desarrollo de escritorio con .NET (incluye el runtime de .NET 10).
Cómo ejecutarlo
Opción A: desde el código fuente
Clona el repositorio o descárgalo con Code → Download ZIP y descomprímelo.
Abre el archivo `SistemaIntegralGraficacion.sln` con Visual Studio.
Presiona F5 para compilar y ejecutar.
Opción B: con el ejecutable
Descarga el `.zip` de la sección Releases y descomprímelo.
Ejecuta `SistemaIntegralGraficacion.exe`.
> Si Windows 11 bloquea el programa (error 0x800711C7), es la función \*Smart App Control\*, que rechaza programas sin firma digital. Ejecuta el proyecto desde Visual Studio o desactívala en \*Seguridad de Windows → Control de aplicaciones y navegador\*.
Controles de los juegos
Módulo	Controles
Pac-Man TESE	Flechas o WASD para mover, `P` para pausar
Fórmula 1	Flechas o WASD: acelerar, frenar y girar
Buscaminas TESE	Clic izquierdo: abrir; clic derecho: bandera
Animación 3D	Arrastrar con el mouse: girar la cámara; rueda: zoom
Misión Orión	Botones de reproducción y línea de tiempo arrastrable
Si las flechas cambian de pestaña en vez de mover al personaje, pulsa el botón Iniciar del juego para devolverle el foco.
Estructura del proyecto
```
SistemaIntegralGraficacion/
├── FormPrincipal.cs        Ventana principal con las pestañas
├── Program.cs              Punto de entrada
├── Logica/
│   └── ConversorColores.cs Conversiones RGB, HEX, HSL y HSV
├── Modulos/
│   ├── ModuloColores.cs
│   ├── ModuloCurvas.cs
│   ├── ModuloImagenes2D.cs
│   ├── ModuloImagenes3D.cs
│   ├── ModuloAnimacion3D.cs
│   ├── ModuloBicicleta.cs
│   ├── ModuloBuscaminas.cs
│   ├── ModuloPacman.cs
│   ├── ModuloFormula1.cs
│   └── ModuloOrion.cs
├── Recursos/               
└── docs/                   Memoria técnica
```
Tecnologías
C# con .NET 10 y Windows Forms
GDI+ (`System.Drawing`) para el dibujo 2D
`System.Numerics` para vectores y matrices 3D
Git y GitHub
