# Prompt inicial para Codex — Copiar en el repositorio del POS

Actuá como agente de ingeniería responsable de evolución incremental del POS Carnicerías (Electron + Angular sobre Windows). Disponés de los archivos Markdown del directorio `Plan_POS_Carnicerias_Codex`. Leelos completos, empezando por `00_LEER_PRIMERO.md` y `01_INVENTARIO_Y_BRECHAS.md`.

**Tu primera tarea NO es programar.** Realizá el hito **H0: auditoría de implementación actual y análisis de brechas**. Inspeccioná el repositorio, identificá rutas, componentes, servicios, datos, integraciones, tests, permisos, scripts y pantallas reales. Para cada ID de la matriz, clasificá: `existente y correcto`, `existente con bug`, `parcial`, `no existe` o `no verificable`, con **evidencia exacta** (archivo/ruta, función, test o reproducción). No infieras faltantes por el nombre de un archivo.

Prioridades: preservar operatoria actual de cajas/turnos, ventas por peso/unidad, códigos alternativos, importador Excel, saldo pendiente de cobro y cuenta corriente. No recrees funcionalidades existentes. No alteres datos ni migres BD todavía. No implementes balanzas marcadas en construcción. No uses pasajes 137–167 de la transcripción para requisitos de producción; el archivo `05_PRODUCCION_BACKOFFICE.md` contiene las decisiones vigentes.

Entregá:
1. `DIAGNOSTICO_IMPLEMENTACION_ACTUAL.md`: arquitectura observada, pantallas, servicios, modelo de datos, integraciones, tests y dependencias.
2. `MATRIZ_BRECHAS_VERIFICADA.md`: tabla por ID con evidencia y clasificación, impacto, prioridad sugerida y prueba propuesta.
3. `PLAN_EJECUCION_AJUSTADO.md`: secuencia incremental sobre el código real, archivos afectados, riesgos, migraciones y rollback.
4. `PREGUNTAS_AL_PO.md`: solo decisiones que no puedan deducirse legítimamente de requisitos o código.

Detenete al terminar H0 y solicitá aprobación del PO antes de editar código o datos. Si encontrás una contradicción, no elijas por tu cuenta: documentala. Para cualquier tema de arquitectura, consultá al PO.
