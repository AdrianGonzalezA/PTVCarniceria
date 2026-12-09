# Catálogo polirrubro demo · La Rústica

**Carga aplicada el 07/12/2026** en `carnicerias_test_visual`, empresa Carniceria Rustica SRL, sucursal Alta Córdoba, lista **Mostrador**. Se agregaron **70 artículos** a los existentes: quedaron **107 activos** (corrección aritmética verificada el 07/12: la tabla de categorías ya sumaba 107), con precio, en las siete categorías acordadas. Hay además un artículo previo inactivo, que se conservó. Los precios del catálogo nuevo son referencias públicas online de Jumbo observadas hoy; no son una cotización de proveedor ni una lista específica de Córdoba. Los artículos anteriores conservan sus precios y no pasan a considerarse investigados por esta carga.

**Ampliación posterior aplicada el 07/12/2026:** 13 altas adicionales; estado al 07/12 **120 activos**, todos con precio Mostrador, en las mismas siete categorías. Ver [detalle y fuentes de la ampliación](ampliacion-catalogo-fotos-2026-12-07.md).

## Distribución e iconos · primera carga de 70 altas

| Categoría | Icono POS | Nuevos | Activos totales |
| --- | --- | ---: | ---: |
| Vacuna | 🐄 | 3 | 38 |
| Cerdo | 🐖 | 8 | 8 |
| Pollos y aves | 🐓 | 5 | 5 |
| Congelados | ❄️ | 8 | 8 |
| Almacén | 🧺 | 22 | 23 |
| Bebidas | 🍾 | 12 | 13 |
| Verdulería | 🥕 | 12 | 12 |

Se reutilizaron los IDs de Vacuno, Porcino y Almacen al renombrarlos; se crearon las cuatro categorías faltantes. La categoría anterior Otros quedó inactiva y conservada. Malbec A pasó a Bebidas. Los rubros no elegidos se distribuyen por similitud: carbón, fiambres, quesos, lácteos y condimentos en Almacén; huevos en Verdulería. La presentación congelada se agrupa en Congelados. Los iconos se resuelven en el POS para estos nombres y sus alias anteriores; una categoría desconocida usa canasta como respaldo, no un punto. No se añadió un selector de iconos en Administración.

## Códigos, precio y existencias

**Corrección posterior del 07/12:** el código principal de todos los productos de La Rústica ahora es igual a su PLU de cinco dígitos; RD y códigos anteriores siguen como alternativos, con los EAN comerciales intactos. Ver [criterio, equivalencias y validación](codificacion-productos-balanzas.md). Los manifiestos y tablas fechados de las cargas conservan sus datos de procedencia.

- **46 EAN13 comerciales**: publicados en el catálogo del supermercado y con dígito de control validado; se cargaron como códigos alternativos de venta.
- **24 artículos por kilo**: el supermercado publica códigos de circulación restringida que empiezan con 2. Se conservan únicamente como procedencia en el manifiesto; no se copian como EAN comerciales de La Rústica. Se usan el código interno RD y el PLU de cinco dígitos para operar. No se inventaron EAN.
- Al realizar esta carga, cada artículo nuevo recibió el código principal `RD-<id del producto en la fuente>` (luego conservado como alternativo al unificar el principal con su PLU) y PLU interno entre 50000 y 50069. Los PLU anteriores, incluido 00123, se conservaron.
- Se usa el precio público `Price`: ARS por kg para granel y ARS por envase completo para unidades. El multiplicador de compra del supermercado no se usa para dividir nuevamente el precio por kg. Los 46 envases elegidos tienen multiplicador 1. No se tomaron costos ni precios de lista inflados del campo ListPrice.
- Existencias **ficticias** de demo: 50 kg o 48 envases por artículo nuevo. Son 70 movimientos iniciales identificados, no compras reales. El costo quedó sin informar y no se habilitó venta sin stock en los artículos nuevos.
- Al hacer la carga inicial se dejaron los impuestos nuevos sin asignar. **Actualización del 07/12:** se completó el IVA de los 120 activos (66 al 10,5% y 54 al 21%); tres asignaciones al 21% son provisorias por decisión del usuario. Ver [revisión fiscal y fuentes](iva-productos-rustica-2026-12-07.md). Esto no sustituye los demás requisitos de emisión ARCA ni su aceptación operativa.

## Productos y fuentes

Observación: 07/12/2026, moneda ARS. EAN indica el código comercial cargado; un guion significa granel con PLU interno. El manifiesto conserva también la URL de consulta pública, la unidad original y la hora UTC de cada observación.

| Categoría | Artículo / presentación | Precio ARS | Unidad | EAN comercial | PLU | Fuente |
| --- | --- | ---: | --- | --- | --- | --- |
| Vacuna | Asado Del Centro  Novillito | 19.965,00 | kg | — | 50000 | [Jumbo](https://www.jumbo.com.ar/asado-del-centro-novillito/p) |
| Vacuna | Picada Especial | 12.999,00 | kg | — | 50001 | [Jumbo](https://www.jumbo.com.ar/picada-especial/p) |
| Vacuna | Picada Comun Novillito | 9.169,00 | kg | — | 50002 | [Jumbo](https://www.jumbo.com.ar/picada-comun-novillito/p) |
| Cerdo | Vacio De Cerdo | 18.349,00 | kg | — | 50003 | [Jumbo](https://www.jumbo.com.ar/vacio-de-cerdo/p) |
| Cerdo | Solomillo De Cerdo Fresco | 17.249,00 | kg | — | 50004 | [Jumbo](https://www.jumbo.com.ar/solomillo-de-cerdo-fresco-3/p) |
| Cerdo | Pechito De Cerdo Fresco | 7.999,00 | kg | — | 50005 | [Jumbo](https://www.jumbo.com.ar/pechito-de-cerdo-fresco-3/p) |
| Cerdo | Milanesa De Cerdo Rebozada | 14.699,00 | kg | — | 50006 | [Jumbo](https://www.jumbo.com.ar/milanesa-de-cerdo-rebozada-2/p) |
| Cerdo | Bondiola de Cerdo Fresca | 10.599,00 | kg | — | 50007 | [Jumbo](https://www.jumbo.com.ar/bondiola-de-cerdo-fresca-x-kg-2-2/p) |
| Cerdo | Matambrito de Cerdo Fresco | 19.899,00 | kg | — | 50008 | [Jumbo](https://www.jumbo.com.ar/matambrito-de-cerdo-fresco-x-kg-3/p) |
| Cerdo | Churrasquito De Cerdo Fresco | 16.449,00 | kg | — | 50009 | [Jumbo](https://www.jumbo.com.ar/churrasquito-de-cerdo-fresco-2/p) |
| Cerdo | Carne Picada de Cerdo 500 Grs | 3.990,00 | unidad | 7798140550587 | 50010 | [Jumbo](https://www.jumbo.com.ar/picada-de-cerdo-e-v/p) |
| Pollos y aves | Milanesas de Pollo | 16.199,00 | kg | — | 50011 | [Jumbo](https://www.jumbo.com.ar/milanesa-de-pollo-rebozada-2/p) |
| Pollos y aves | Pollo Parrillero | 5.649,00 | kg | — | 50012 | [Jumbo](https://www.jumbo.com.ar/pollo-parrillero-preparacion-propia/p) |
| Pollos y aves | Medallon De Pollo | 13.990,00 | kg | — | 50013 | [Jumbo](https://www.jumbo.com.ar/medallon-de-pollo/p) |
| Pollos y aves | Muslo De Pollo Cristal | 10.999,00 | kg | — | 50014 | [Jumbo](https://www.jumbo.com.ar/muslo-de-pollo-cristal-3/p) |
| Pollos y aves | Suprema De Pollo Granel Fresca | 12.449,00 | kg | — | 50015 | [Jumbo](https://www.jumbo.com.ar/suprema-de-pollo-granel-fresca/p) |
| Congelados | Mc Cain - Papas Fritas Corte Tradicional X 400 Gr | 5.350,00 | unidad | 7797906000700 | 50016 | [Jumbo](https://www.jumbo.com.ar/mc-cain-papas-fritas-corte-tradicional-x-400-gr/p) |
| Congelados | Filet Merluza Rebozada X 1 Kg Grangys | 18.990,00 | unidad | 7798068288142 | 50017 | [Jumbo](https://www.jumbo.com.ar/filet-merluza-rebozada-x-1-kg-grangys-2/p) |
| Congelados | Arvejas Congeladas 350 Grs Green Life | 4.600,00 | unidad | 7790670052609 | 50018 | [Jumbo](https://www.jumbo.com.ar/arveja-green-life-350-gr/p) |
| Congelados | Espinaca Supercongelada 400 Grs Lucchetti | 4.150,00 | unidad | 7790070036315 | 50019 | [Jumbo](https://www.jumbo.com.ar/espinaca-lucchetti-400-gr/p) |
| Congelados | Hamburguesas Paty De Carne 4 U - 480 Gr | 16.400,00 | unidad | 7790670050605 | 50020 | [Jumbo](https://www.jumbo.com.ar/hamburguesas-paty-de-carne-4-u-480-gr/p) |
| Congelados | Nuggets de Pollo 720 Grs Sadia | 14.900,00 | unidad | 7891515547066 | 50021 | [Jumbo](https://www.jumbo.com.ar/chicken-fingers-sadia-720-gr/p) |
| Congelados | Nuggets de Pollo 400 Grs Swift | 8.100,00 | unidad | 7790360982445 | 50022 | [Jumbo](https://www.jumbo.com.ar/bocaditos-de-pollo-x-400-gr-swift/p) |
| Congelados | Supremas de Pollo Rebozadas 480 Grs Sadia | 10.100,00 | unidad | 7891515575014 | 50023 | [Jumbo](https://www.jumbo.com.ar/supremas-de-pollo-sadia-480-gr/p) |
| Almacén | Arroz Ala Grano Largo Fino - 1 Kg | 2.249,00 | unidad | 7791120031557 | 50024 | [Jumbo](https://www.jumbo.com.ar/arroz-ala-grano-largo-fino-1-kg/p) |
| Almacén | Arroz Ala Doble 500 Gr | 2.200,00 | unidad | 7791120021565 | 50025 | [Jumbo](https://www.jumbo.com.ar/arroz-ala-doble-500-gr/p) |
| Almacén | Fideos Lucchetti Foratini X500g | 1.950,00 | unidad | 7790070336392 | 50026 | [Jumbo](https://www.jumbo.com.ar/fideos-lucchetti-foratini-x500g/p) |
| Almacén | Fideos Guiser Lucchetti Tirabuzon 500gr | 2.000,00 | unidad | 7790070336026 | 50027 | [Jumbo](https://www.jumbo.com.ar/fideos-guiser-lucchetti-tirabuzon-500gr/p) |
| Almacén | Fideos Guiser Lucchetti Spaghetti 500gr | 2.000,00 | unidad | 7790070336385 | 50028 | [Jumbo](https://www.jumbo.com.ar/fideos-guiser-lucchetti-spaghetti-500gr/p) |
| Almacén | Aceite De Girasol 900 Ml Cocinero | 4.650,00 | unidad | 7790070012050 | 50029 | [Jumbo](https://www.jumbo.com.ar/aceite-de-girasol-900-ml-cocinero/p) |
| Almacén | Aceite De Girasol Cocinero 1.5 L | 7.350,00 | unidad | 7790060023684 | 50030 | [Jumbo](https://www.jumbo.com.ar/aceite-de-girasol-cocinero-1-5-l/p) |
| Almacén | Yerba Mate Suave Playadito 500 Gr | 2.791,00 | unidad | 7793704000911 | 50031 | [Jumbo](https://www.jumbo.com.ar/yerba-mate-suave-playadito-500-gr/p) |
| Almacén | Yerba Mate Suave 1 Kg Playadito | 5.208,00 | unidad | 7793704000928 | 50032 | [Jumbo](https://www.jumbo.com.ar/yerba-mate-playadito-suave-1-kg/p) |
| Almacén | Azúcar Molida 1 Kg Ledesma | 1.762,00 | unidad | 7792540250450 | 50033 | [Jumbo](https://www.jumbo.com.ar/azucar-ledesma-superior-x/p) |
| Almacén | Harina 0000 Morixe 1 Kg | 1.650,00 | unidad | 7790199000020 | 50034 | [Jumbo](https://www.jumbo.com.ar/harina-0000-morixe-1-kg/p) |
| Almacén | Harina Leudante Morixe 1 Kg | 2.050,00 | unidad | 7790199000051 | 50035 | [Jumbo](https://www.jumbo.com.ar/harina-leudante-morixe-1-kg/p) |
| Almacén | Leche La Serenisima Entera Bot 1l | 3.400,00 | unidad | 7790742335500 | 50036 | [Jumbo](https://www.jumbo.com.ar/leche-la-serenisima-entera-bot-1l/p) |
| Almacén | Leche La Serenisima Liviana Bot 1l | 3.400,00 | unidad | 7790742335609 | 50037 | [Jumbo](https://www.jumbo.com.ar/leche-la-serenisima-liviana-bot-1l/p) |
| Almacén | Crema La Serenisima Batir 330ml | 6.000,00 | unidad | 7790742141101 | 50038 | [Jumbo](https://www.jumbo.com.ar/crema-la-serenisima-batir-330ml/p) |
| Almacén | Dulce De Leche La Serenisima Clasico 400g | 4.500,00 | unidad | 7790742625304 | 50039 | [Jumbo](https://www.jumbo.com.ar/dulce-de-leche-la-serenisima-clasico-400g-2/p) |
| Almacén | Jamon Cocido Fetas Finas 200 Grs Paladini | 9.390,00 | unidad | 7790079022593 | 50040 | [Jumbo](https://www.jumbo.com.ar/jamon-paladini-cocido-fetas-finas-x-200-gr/p) |
| Almacén | Jamón Cocido Premium Feteado 150 Grs Paladini | 6.690,00 | unidad | 7790079021619 | 50041 | [Jumbo](https://www.jumbo.com.ar/jamon-cocido-linea-permi-paladini-x-150-gr/p) |
| Almacén | Carbón Premium Las Brasas X 4kgs | 9.999,00 | unidad | 7798016338387 | 50042 | [Jumbo](https://www.jumbo.com.ar/carbon-premium-las-brasas-x-4kgs-2/p) |
| Almacén | Sal Dos Anclas Gruesa 500gr | 1.600,00 | unidad | 7792900613079 | 50043 | [Jumbo](https://www.jumbo.com.ar/sal-dos-anclas-gruesa-500gr-2/p) |
| Almacén | Sal Fina Dos Anclas 500 Gr | 1.700,00 | unidad | 7792900000428 | 50044 | [Jumbo](https://www.jumbo.com.ar/sal-fina-dos-anclas-500-gr-3/p) |
| Almacén | Queso Cremon Cremoso La Serenisima Fraccionado Aprox 1 Kg | 17.900,00 | kg | — | 50045 | [Jumbo](https://www.jumbo.com.ar/queso-cremon-cremoso-la-serenisima-fraccionado-aprox-1-kg/p) |
| Bebidas | Gaseosa Coca-cola Sabor Original 2.25 L | 6.350,00 | unidad | 7790895000997 | 50046 | [Jumbo](https://www.jumbo.com.ar/gaseosa-coca-cola-sabor-original-2-25-l/p) |
| Bebidas | Gaseosa Sprite Lima-limón 2,25 Lt | 6.350,00 | unidad | 7790895001000 | 50047 | [Jumbo](https://www.jumbo.com.ar/gaseosa-sprite-lima-limon-2-25-lt/p) |
| Bebidas | Gaseosa Cola Sin Azúcar 1.75 Lts Coca Cola | 5.650,00 | unidad | 7790895012259 | 50048 | [Jumbo](https://www.jumbo.com.ar/gaseosa-coca-cola-zero-1-75lt/p) |
| Bebidas | Gaseosa Schweppes Tónica 1.5 L | 5.250,00 | unidad | 7790895006715 | 50049 | [Jumbo](https://www.jumbo.com.ar/gaseosa-schweppes-tonica-1-5-l/p) |
| Bebidas | Agua Sin Gas Villavicencio 2 L | 3.400,00 | unidad | 7799155000197 | 50050 | [Jumbo](https://www.jumbo.com.ar/agua-sin-gas-villavicencio-2-l/p) |
| Bebidas | Agua Villavicencio Con Gas 1.5lt | 3.500,00 | unidad | 7799155000210 | 50051 | [Jumbo](https://www.jumbo.com.ar/agua-villavicencio-con-gas-1-5lt/p) |
| Bebidas | Agua Mineral Sin Gas 500 Ml Villavicencio | 2.300,00 | unidad | 7799155000173 | 50052 | [Jumbo](https://www.jumbo.com.ar/agua-sin-gas-villavicencio-500-ml/p) |
| Bebidas | Agua Villavicencio Pet Sin Gas 750 Ml | 2.850,00 | unidad | 7790315058201 | 50053 | [Jumbo](https://www.jumbo.com.ar/agua-villavicencio-pet-sin-gas-750-ml/p) |
| Bebidas | Cerveza Quilmes Clasica 710cc | 3.830,00 | unidad | 7792798014835 | 50054 | [Jumbo](https://www.jumbo.com.ar/cerveza-quilmes-clasica-710cc/p) |
| Bebidas | Vino Tinto Clásico 750 Cc Toro | 3.150,00 | unidad | 7790314003226 | 50055 | [Jumbo](https://www.jumbo.com.ar/vino-tinto-clasico-750-cc-toro/p) |
| Bebidas | Vino Blanco 1 Lts Toro | 2.100,00 | unidad | 7790314063848 | 50056 | [Jumbo](https://www.jumbo.com.ar/vino-toro-clasico-blanco-1lt-brk/p) |
| Bebidas | Saborizada Aquarius Manzana 2.25lt | 4.300,00 | unidad | 7790895003301 | 50057 | [Jumbo](https://www.jumbo.com.ar/saborizada-aquarius-manzana-2-25lt/p) |
| Verdulería | Papa Cepillada Granel Por Kg | 2.199,00 | kg | — | 50058 | [Jumbo](https://www.jumbo.com.ar/papa-cepillada-granel-por-kg-2/p) |
| Verdulería | Tomate Perita Por Kg | 7.299,00 | kg | — | 50059 | [Jumbo](https://www.jumbo.com.ar/tomate-perita-por-kg-4/p) |
| Verdulería | Cebolla Superior Por Kg | 1.899,00 | kg | — | 50060 | [Jumbo](https://www.jumbo.com.ar/cebolla-superior-por-kg/p) |
| Verdulería | Zanahoria Por Kg | 1.499,00 | kg | — | 50061 | [Jumbo](https://www.jumbo.com.ar/zanahoria-por-kg-4/p) |
| Verdulería | Manzana Roja Por Kg | 3.899,00 | kg | — | 50062 | [Jumbo](https://www.jumbo.com.ar/manzana-roja-por-kg-2/p) |
| Verdulería | Banana Ecuador X Kg | 3.599,00 | kg | — | 50063 | [Jumbo](https://www.jumbo.com.ar/banana-ecuador-x-kg-2/p) |
| Verdulería | Lechuga Capuchina Por Kg | 2.499,00 | kg | — | 50064 | [Jumbo](https://www.jumbo.com.ar/lechuga-capuchina-por-kg-2/p) |
| Verdulería | Zapallo Inglés Por Kg | 2.999,00 | kg | — | 50065 | [Jumbo](https://www.jumbo.com.ar/zapallo-ingles-por-kg-2/p) |
| Verdulería | Cebolla De Verdeo Por U | 1.899,00 | unidad | 7795254526439 | 50066 | [Jumbo](https://www.jumbo.com.ar/cebolla-de-verdeo-por-u/p) |
| Verdulería | Huevos Blancos 12 Un | 4.810,00 | unidad | 7790147547591 | 50067 | [Jumbo](https://www.jumbo.com.ar/huevos-blancos-12-un-maxima/p) |
| Verdulería | Huevos Blancos 6 Un | 2.430,00 | unidad | 7790147547577 | 50068 | [Jumbo](https://www.jumbo.com.ar/huevos-blancos-6-u-maxima/p) |
| Verdulería | Huevos Blancos 30 Un Maxima | 8.900,00 | unidad | 7790147547607 | 50069 | [Jumbo](https://www.jumbo.com.ar/huevos-blancos-30-un-maxima-2/p) |

## Reproducción y verificación

La carga queda en [SQL de laboratorio](../../tools/sql/20261207_lab_rustica_polirrubro.sql), con identidad explícita de base/empresa/sucursal, transacción serializable, control de conflictos y códigos deterministas. El [manifiesto de procedencia](../../tools/data/rustica-demo-catalog-20261207.json) contiene los 70 registros y sus fuentes. Repetir la carga no resetea existencias, no duplica movimientos y no reescribe precios anteriores. Se ejecutó dos veces y las consultas posteriores confirmaron 70 productos nuevos, 70 saldos, 70 movimientos iniciales, 46 alternativas EAN y los 83 registros de migración originales. Todos los artículos activos de las siete categorías tienen precio vigente en Mostrador.

Respaldo previo: `.local-backups/rustica-catalog-before-20261207.dump`, 606480 bytes, SHA-256 `b1d764bc0515c701fee5fe845c18ae39da779dbbedf07b131985c74e7085bd66`; `pg_restore -l` leyó 814 entradas. El respaldo no se versiona. No se creó otra base ni se restauraron datos.

## Terminología de caja

El POS, los mensajes administrativos y los informes utilizan **Abrir caja**, **Cierre de caja**, **Cerrar caja** y **Rendición de caja**. El histórico se presenta como Aperturas y cierres. Los nombres internos de contratos, endpoints y claves `CashierShift`/`shiftId` permanecen compatibles; no se migraron históricos por un cambio de vocabulario.

Se compilaron Web y Electron y se preparó el bundle conservando los archivos antiguos que pudiera usar una ventana abierta. A pedido del usuario, se reabrió Caja A con el perfil existente `caja-rustica-a`, sin inspeccionar su contenido. La API 5197 también se reinició con el binario Debug actual compilado y probado; respondió healthy en localhost y usa la misma base autorizada. La validación visual y el recorrido de venta quedan a cargo del usuario.

## Controles ejecutados

- Prueba previa del POS: se reprodujeron los iconos faltantes y el texto antiguo; después pasaron los 82 casos focalizados.
- Regresión Web: **308/308** con `npm test --prefix src/Carnicerias.Web -- --watch=false --runner-config=vitest-shared-pc.config.mts`. La configuración opcional limita a dos procesos sin cambiar los timeouts ni omitir pruebas.
- Electron: **112/112** con `npm run electron:test --prefix src/Carnicerias.Pos -- --maxWorkers=2`.
- .NET arquitectura: **126/126**, ninguna omitida, sin ejecutar la suite de integración que requiere otra base.
- Lint Web, build Web, build Electron y stage Web aprobados. El build conserva avisos anteriores de tamaño SCSS y módulos CommonJS; no se bajaron umbrales.
- En la primera regresión completa se detectaron referencias de pruebas al texto Turnos, una expectativa de noviembre ligada al calendario y timeouts por concurrencia. Se actualizaron las referencias; la prueba fiscal ahora verifica que se mantengan las dos fechas aplicadas al paginar, independientemente del mes actual. La regresión completa pasó con dos procesos.
- Revisión de alcance: sin nuevas dependencias, sin migraciones, sin modificación de cobros/ventas, sin EAN de peso variable copiados como códigos globales. Se conservaron los cambios locales anteriores ajenos a esta tarea.

## Navegación de catálogo · actualización del 07/12

Vacuna queda como categoría inicial cuando no existe una preferencia local válida. Usar al abrir permite cambiarla explícitamente para esta caja en esta computadora. El buscador ahora consulta por texto parcial sin Enter desde tres caracteres, con 250 ms de pausa, sin abrir ni agregar productos automáticamente. Se conservan las lecturas exactas con Enter. Es un cambio de interfaz: no agrega datos ni requiere migraciones. Contrato: [navegación del catálogo](../../SPEC-pos-catalog-navigation.md).

Verificación de navegación: **90 pruebas POS y 316 Web aprobadas**, lint/build/stage correctos. Categoría preferida, su ausencia, fallo de almacenamiento, escritura sin Enter, respuesta antigua de texto/código, limpiar y destruir la pantalla cubiertos. La ventana abierta no fue recargada ni inspeccionada por el agente.

## Pan en despensa · actualización del 09/12/2026

Se incorporaron dos artículos en **Almacén**, el rubro existente para despensa. Se mantienen las siete categorías. Estado verificado después de la carga: **122 productos activos**, todos con IVA (67 al 10,5% y 55 al 21%).

| Código / PLU | Producto | Venta | Precio final ARS | IVA | EAN comercial | Stock inicial ficticio |
| --- | --- | --- | ---: | ---: | --- | ---: |
| 50083 | Pan común fresco por kg | kg, pesable | 6.990,00/kg | 10,5% | No corresponde | 50 kg |
| 50084 | Pan blanco Bimbo 400 g | unidad / paquete | 6.020,00 | 21% | 7793890261233 | 24 paquetes |

Precios de referencia, no cotización: pan a granel según [mediana de Irene](https://irene.ar/comparar/pan-frances); Bimbo según precio de lista Carrefour publicado en [Historial](https://historial.com.ar/producto/pan-blanco-bimbo-400-grs). Presentación y EAN contrastados en [Promoductos](https://promoductos.com.ar/producto/pan-bimbo-blanco-x-400-g-6742). La clasificación del pan común supone harina de trigo y venta sin preenvasar, conforme al artículo 28 inciso a punto 7 de la [Ley de IVA](https://www.argentina.gob.ar/normativa/nacional/decreto-280-1997-42701/actualizacion). Bimbo se carga al 21% por tratarse de pan industrial preenvasado, según lo solicitado.

Carga reproducible en [SQL de panes](../../tools/sql/20261209_lab_rustica_pan.sql) y [manifiesto de procedencia](../../tools/data/rustica-pan-20261209.json). Se aplicó y repitió en la misma base autorizada: exactamente dos productos/precios/reglas IVA y dos movimientos iniciales; stock conservado en la repetición y un EAN activo de venta para Bimbo. Se conservan ventas, reservas y artículos anteriores. La consulta posterior confirmó unidad, modo de venta, precio Mostrador y alícuota de ambos productos. Sin operaciones de venta ni inspección de ventanas.
