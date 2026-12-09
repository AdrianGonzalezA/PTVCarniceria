# Instrucción a Codex — Ajustar plan H0 con decisiones del PO

## Objetivo

Incorporar las 17 respuestas aprobadas del Product Owner contenidas en `DECISIONES_PO_H0.md` al relevamiento y plan de ejecución del POS Carnicerías, **sin implementar cambios todavía**.

## Insumos obligatorios

- `DIAGNOSTICO_IMPLEMENTACION_ACTUAL.md`
- `MATRIZ_BRECHAS_VERIFICADA.md`
- `PREGUNTAS_AL_PO.md`
- `PLAN_EJECUCION_AJUSTADO.md`
- `DECISIONES_PO_H0.md` (adjunto)

## Trabajo autorizado: solo análisis y documentación

1. Leer los cinco documentos y contrastar cada respuesta con la implementación real y la matriz de brechas.
2. Actualizar el registro de preguntas: 16 respuestas cerradas y Q1 con aclaración acotada pendiente sobre filtro de cierre anterior. No inventar respuestas.
3. Actualizar matriz de brechas, dependencias, riesgos, etapas y criterios de aceptación por ID; distinguir «ya implementado», «corregir», «extender» y «nuevo».
4. Proponer incrementos pequeños y verificables, priorizando regresiones y reutilización de funcionalidad existente.
5. Identificar migraciones necesarias, su impacto, respaldo, reversión y pruebas; **no ejecutarlas**.
6. Señalar decisiones que podrían contradecir el comportamiento actual y presentar opciones antes de alterar flujos.
7. Entregar plan incremental con archivos afectados previstos, pruebas automáticas/manuales, evidencia esperada y criterios de aceptación por incremento.
8. Presentar una propuesta concreta de **primer incremento de bajo riesgo** para autorización separada del PO.

## Restricciones estrictas

- **No modificar código fuente, esquemas, datos, migraciones ni configuraciones operativas.** Solo documentación de planificación.
- No crear ni clonar bases de datos. Respetar el entorno de desarrollo autorizado y las reglas H0.
- No reimplementar funcionalidades existentes ni generar pantallas duplicadas.
- No recalcular comprobantes históricos ni inventar datos fiscales.
- No comenzar una etapa por considerar aprobado este documento. Solicitar autorización expresa para cada incremento.

## Entregables

- Matriz de brechas actualizada y trazable a cada Q/ID.
- Plan de ejecución ajustado, por etapas, con dependencias, pruebas y aceptación.
- Registro de decisiones del PO y único punto Q1 por aclarar.
- Propuesta de primer incremento para aprobación, sin ejecución.
