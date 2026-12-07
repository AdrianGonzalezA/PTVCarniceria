# Ampliación de catálogo por relevamiento del cliente · 07/12/2026

Aplicada a La Rústica / Alta Córdoba, lista Mostrador, en la única base de laboratorio carnicerias_test_visual. Se agregaron **13 productos**: un gruyere, seis vinos y seis frutas/verduras; se mantuvieron las siete categorías y sus iconos. Vacuna continúa como predeterminada. Las marcas de vinos son una selección real para la demo, no una afirmación de que las fotos permitan identificar esas etiquetas.

**Actualización posterior del 07/12:** se unificó el código principal con el PLU numérico de cinco dígitos. RD permanece como alternativo; los EAN se conservaron. Ver [codificación de balanzas](codificacion-productos-balanzas.md).

## Altas y fuentes

Referencias públicas online de Jumbo observadas el 07/12/2026. ARS por kg o botella de 750 ml. No son costos de proveedor ni precios específicos de Córdoba. Zapallo coreano dulce es la denominación de la fuente para la referencia elegida del tipo anco.

| Categoría | Producto | Precio ARS | Unidad | EAN comercial | PLU | Fuente |
| --- | --- | ---: | --- | --- | --- | --- |
| Almacén | Queso Gruyere Horma x 1 Kg La Quesera | 52.690,00 | kg | — | 50070 | [Jumbo](https://www.jumbo.com.ar/queso-gruyere-1-kg-la-quesera/p) |
| Bebidas | Vino Alma Mora Malbec 750cc | 8.204,00 | unidad | 7790240042108 | 50071 | [Jumbo](https://www.jumbo.com.ar/vino-alma-mora-malbec-750cc/p) |
| Bebidas | Vino Malbec 750 Cc Killka | 11.000,00 | unidad | 7798074865191 | 50072 | [Jumbo](https://www.jumbo.com.ar/vino-malbec-750-cc-killka/p) |
| Bebidas | Vino Cabernet Sauvignon 750 Ml Benjamin | 7.100,00 | unidad | 7790070760562 | 50073 | [Jumbo](https://www.jumbo.com.ar/vino-cabernet-sauvignon-750-ml-benjamin/p) |
| Bebidas | Vino Chardonnay 750 Cc Santa Julia | 7.350,00 | unidad | 7791728247800 | 50074 | [Jumbo](https://www.jumbo.com.ar/vino-santa-julia-chardonnay-750cc/p) |
| Bebidas | Vino Sauvignon Blanc X 750 Cc Alambrado | 11.800,00 | unidad | 7791728006407 | 50075 | [Jumbo](https://www.jumbo.com.ar/vino-sauvignon-blanc-x-750-cc-alambrado/p) |
| Bebidas | Vino Rosado Malbec 750 Cc La Linda | 11.700,00 | unidad | 7791203003389 | 50076 | [Jumbo](https://www.jumbo.com.ar/vino-rose-750-cc-finca-la-linda-2/p) |
| Verdulería | Naranja Ombligo Elegida Por Kg | 2.499,00 | kg | — | 50077 | [Jumbo](https://www.jumbo.com.ar/naranja-ombligo-elegida-por-kg-2/p) |
| Verdulería | Mandarina Murcot Por Kg | 3.299,00 | kg | — | 50078 | [Jumbo](https://www.jumbo.com.ar/mandarina-murcot-por-kg/p) |
| Verdulería | Limón X Kg | 2.999,00 | kg | — | 50079 | [Jumbo](https://www.jumbo.com.ar/limon-x-kg/p) |
| Verdulería | Pera Packhan Elegida Por Kg | 3.899,00 | kg | — | 50080 | [Jumbo](https://www.jumbo.com.ar/pera-packhan-elegida-por-kg-2/p) |
| Verdulería | Zapallo Coreano Dulce Por Kg | 3.999,00 | kg | — | 50081 | [Jumbo](https://www.jumbo.com.ar/zapallo-coreano-dulce-por-kg-2/p) |
| Verdulería | Repollo Blanco Por Kg | 1.999,00 | kg | — | 50082 | [Jumbo](https://www.jumbo.com.ar/repollo-blanco-por-kg/p) |

Se comprobaron los seis EAN13 de las botellas contra el catálogo público y su dígito de control. Los siete artículos por kg usan código interno RD y PLU, sin copiar como EAN comercial el código restringido del supermercado. PLU 50070–50082. Stock ficticio inicial: 50 kg por artículo pesable o 48 botellas; costos e impuestos nuevos sin suponer. No se duplicó carbón ni se inventó un corte al vacío adicional.

## Estado comprobado

| Categoría | Activos actuales |
| --- | ---: |
| Vacuna | 38 |
| Cerdo | 8 |
| Pollos y aves | 5 |
| Congelados | 8 |
| Almacén | 24 |
| Bebidas | 19 |
| Verdulería | 18 |
| **Total** | **120** |

Consulta posterior: 120 activos, 66 pesables, cero activos sin precio vigente en Mostrador; un producto anterior inactivo conservado (121 filas de producto en total). La primera carga se había descrito como 106, pero su desglose ya sumaba 107; se corrigió esa cifra documental, sin alterar artículos anteriores.

Respaldo previo custom verificado con pg_restore -l: 624648 bytes, SHA256 98fa5a314773ecec6ada374786ec6471124d28825e0b07ece861c303bc029556, conservado localmente fuera de Git. Carga ejecutada dos veces: mismas cantidades de productos, precios, códigos, inventarios y movimientos después de la primera ejecución. Huellas antes/después iguales para productos, precios, inventario y códigos anteriores, y categorías. Los 13 nuevos tienen precio y stock en Alta Córdoba. Sin migraciones ni cambios de aplicación.

## Simulador solicitado

Se compiló y abrió el simulador Electron de balanza y QR para La Rústica. El canal local respondió con lectura estable y QR disponible de la empresa correcta. No se inspeccionaron ventanas ni se agregaron artículos a un ticket para validar. El simulador consulta los 66 artículos pesables activos; puede incluir queso o verdulería además de carnes. El recorrido visual queda a cargo del usuario.

## Artefactos

- [Manifiesto con fuentes y horas de consulta](../../tools/data/rustica-demo-expansion-20261207.json).
- [Carga idempotente y validaciones](../../tools/sql/20261207_lab_rustica_expansion_fotos.sql).
- [Relevamiento visual previo](relevamiento-fotos-cliente-2026-12-07.md).
