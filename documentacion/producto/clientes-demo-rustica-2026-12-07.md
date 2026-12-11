# Clientes de demo de La Rústica

Actualizado: 11/12/2026. Se reemplazaron las quince fichas con CUIT ficticio por razones sociales, CUIT, domicilio y condición fiscal consultados en el padrón A5 de ARCA producción. La facturación sigue en homologación. No se emitieron facturas para certificar CAE de cada receptor. La consulta al padrón de homologación no estuvo disponible: la validación en producción no garantiza por sí sola una autorización en homologación.

Buscar **DEMO**, **ARCOR**, **COTO** o **UNIVERSIDAD** en Comprobantes. No hace falta reiniciar la caja: realizar una nueva búsqueda. El sufijo DEMO distingue estas fichas. Los contactos example.invalid y teléfonos de prueba se conservan y no sirven para enviar comprobantes reales.

Quedan 20 fichas: cinco consumidores finales ficticios con DNI de prueba, diez responsables inscriptos y cinco exentos verificados. Las cinco fichas monotributistas ficticias se reconvirtieron a responsables inscriptos con códigos DEMO-RI-06 a DEMO-RI-10, conservando sus identificadores internos. No se asignaron condiciones monotributistas inventadas a CUIT reales. Para probar monotributo queda pendiente incorporar un receptor verificable. Los DNI CF no están validados en padrón; usar datos reales cuando la operación requiera identificación.

| Código | Receptor de prueba | Condición | CUIT |
|---|---|---|---|
| DEMO-RI-01 | ARCOR S A I C (DEMO) | Responsable inscripto | 30502793175 |
| DEMO-RI-02 | MERCADOLIBRE S.R.L. (DEMO) | Responsable inscripto | 30703088534 |
| DEMO-RI-03 | TELECOM ARGENTINA SOCIEDAD ANONIMA (DEMO) | Responsable inscripto | 30639453738 |
| DEMO-RI-04 | INC S. A. (DEMO) | Responsable inscripto | 30687310434 |
| DEMO-RI-05 | YPF S. A. (DEMO) | Responsable inscripto | 30546689979 |
| DEMO-RI-06 | COTO CENTRO INTEGRAL DE COMERCIALIZACION SOCIEDAD ANONIMA (DEMO) | Responsable inscripto | 30548083156 |
| DEMO-RI-07 | CENCOSUD S A (DEMO) | Responsable inscripto | 30590360763 |
| DEMO-RI-08 | DIA ARGENTINA S A (DEMO) | Responsable inscripto | 30685849751 |
| DEMO-RI-09 | BANCO BBVA ARGENTINA S. A. (DEMO) | Responsable inscripto | 30500003193 |
| DEMO-RI-10 | BANCO DE LA NACION ARGENTINA (DEMO) | Responsable inscripto | 30500010912 |
| DEMO-EXE-01 | UNIVERSIDAD NACIONAL DE CORDOBA (DEMO) | Exento | 30546670623 |
| DEMO-EXE-02 | UNIVERSIDAD DE BUENOS AIRES (DEMO) | Exento | 30546666561 |
| DEMO-EXE-03 | UNIVERSIDAD NACIONAL DE LA PLATA (DEMO) | Exento | 30546666707 |
| DEMO-EXE-04 | UNIVERSIDAD TECNOLOGICA NACIONAL (DEMO) | Exento | 30546671166 |
| DEMO-EXE-05 | FUNDACION DE LA UNIVERSIDAD NACIONAL DE ROSARIO (DEMO) | Exento | 30652190053 |

## Aplicación y conservación

[Manifiesto vigente](../../tools/data/rustica-demo-customers-verified-20261211.json) y [actualización SQL](../../tools/sql/20261211_lab_rustica_verified_demo_customers.sql). Sólo admite carnicerias_test_visual, los quince identificadores originales y la empresa de La Rústica. Valida identidad anterior o nueva y detecta conflictos. Aplicado y repetido: quince fichas coinciden con el manifiesto; segunda ejecución sin cambios. Se conservaron otras fichas, contactos, actividad y permisos de crédito. No se tocaron ventas, pagos ni saldos. Respaldo previo local: .local-backups/demo-20261211/customers-before-verified-cuits.json.

La carga del 07/12 ([manifiesto histórico](../../tools/data/rustica-demo-customers-20261207.json), [SQL histórico](../../tools/sql/20261207_lab_rustica_demo_customers.sql)) contiene CUIT inventados: queda como antecedente y no debe reaplicarse sobre esta actualización.

Fuentes públicas de identificación: [COTO](https://www.coto.com.ar/institucional/index.asp), [DIA](https://diaonline.supermercadosdia.com.ar/terminos-y-condiciones), [Cencosud](https://www.jumbomas.com.ar/reglamento-general-de-programas-de-fidelidad-cencosud-sa), [UBA](https://portalpagos.uba.ar/sponsors), [UNLP](https://unlp.edu.ar/wp-content/uploads/2025/12/Ficha_de_convocatoria_TSI_182-2025.pdf). Condición fiscal y domicilio se tomaron de las consultas A5 autenticadas, no de suposiciones por nombre.

El rechazo 10015 de Manos Unidas quedó excluido de la campanita mediante el identificador de esa venta en la configuración local de notificaciones. La venta y su rechazo permanecen en el historial; cambiar la ficha del cliente sólo afecta selecciones futuras.
