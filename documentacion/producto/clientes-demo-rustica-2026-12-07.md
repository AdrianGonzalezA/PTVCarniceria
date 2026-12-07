# Clientes demo de La Rústica

Carga: 07/12/2026. Veinte fichas ficticias para practicar búsqueda y selección fiscal; no provienen del padrón ni acreditan situaciones fiscales reales. Los CUIT tienen dígito verificador para pasar la validación local; no se consultaron ni validaron en ARCA. Los consumidores finales usan DNI ficticio. Contactos y domicilios también son ficticios; correo en example.invalid y teléfono de prueba.

Cinco clientes por condición: consumidor final, responsable inscripto, monotributista y exento. Todos activos, con cuenta corriente deshabilitada. No se cargan deudas, saldos ni movimientos.

## Buscar en la caja

En Comprobantes, buscar **DEMO** para ver el grupo, o **Ana**, **Algarrobo**, **Pablo**, **Horizonte** para probar nombres. También admiten código, documento, correo y teléfono. No hace falta reiniciar la caja; escribir una nueva búsqueda para consultar las fichas.

| Código | Nombre de prueba | Condición fiscal | Documento |
|---|---|---|---|
| DEMO-CF-01 | Ana María Fernández (DEMO) | Consumidor final | DNI 90001001 |
| DEMO-CF-02 | José Luis Pérez (DEMO) | Consumidor final | DNI 90001002 |
| DEMO-CF-03 | Lucía Gómez (DEMO) | Consumidor final | DNI 90001003 |
| DEMO-CF-04 | Martín López (DEMO) | Consumidor final | DNI 90001004 |
| DEMO-CF-05 | Carolina Díaz (DEMO) | Consumidor final | DNI 90001005 |
| DEMO-RI-01 | Distribuidora El Algarrobo S.R.L. (DEMO) | Responsable inscripto | CUIT 30999900069 |
| DEMO-RI-02 | Restaurante Los Aromos S.A. (DEMO) | Responsable inscripto | CUIT 30999900077 |
| DEMO-RI-03 | Comercial Sierra Clara S.R.L. (DEMO) | Responsable inscripto | CUIT 30999900085 |
| DEMO-RI-04 | Servicios Río Verde S.A. (DEMO) | Responsable inscripto | CUIT 30999900093 |
| DEMO-RI-05 | Alimentos La Cañada S.R.L. (DEMO) | Responsable inscripto | CUIT 30999900107 |
| DEMO-MONO-01 | Mariana Suárez (DEMO) | Monotributista | CUIT 20999900119 |
| DEMO-MONO-02 | Pablo Méndez (DEMO) | Monotributista | CUIT 20999900128 |
| DEMO-MONO-03 | Valentina Rojas (DEMO) | Monotributista | CUIT 20999900136 |
| DEMO-MONO-04 | Diego Acosta (DEMO) | Monotributista | CUIT 20999900144 |
| DEMO-MONO-05 | Sofía Molina (DEMO) | Monotributista | CUIT 20999900152 |
| DEMO-EXE-01 | Asociación Civil Manos Unidas (DEMO) | Exento | CUIT 30999900166 |
| DEMO-EXE-02 | Fundación Puente del Sur (DEMO) | Exento | CUIT 30999900174 |
| DEMO-EXE-03 | Biblioteca Popular Horizonte (DEMO) | Exento | CUIT 30999900182 |
| DEMO-EXE-04 | Cooperadora Escolar Los Lapachos (DEMO) | Exento | CUIT 30999900190 |
| DEMO-EXE-05 | Club Social El Encuentro (DEMO) | Exento | CUIT 30999900204 |

## Carga y conservación

Datos reproducibles en [manifiesto](../../tools/data/rustica-demo-customers-20261207.json) y [SQL](../../tools/sql/20261207_lab_rustica_demo_customers.sql). El script solo admite carnicerias_test_visual y la empresa de La Rústica; es transaccional y no sobrescribe códigos o documentos en conflicto. Al repetirlo usa los mismos identificadores y no duplica fichas. Verifica las fichas previas dentro de la transacción.

Resultado aplicado: 20 altas, cinco por condición. Se conservaron las seis fichas previas de la base. Respaldo verificado de 1192532 bytes, SHA-256 `7bb26376dc9b52c6e7705abb8f4913ac1fe57ba9cad77da9c32eb471a2a3ceea`; evidencia local en .local-backups/demo-customers-verification-20261207.json. No se consultó ARCA, no se emitieron comprobantes ni se inspeccionaron ventanas.
