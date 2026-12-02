{{- define "lumini-service.name" -}}
{{- default .Release.Name .Values.nameOverride -}}
{{- end -}}

{{- define "lumini-service.labels" -}}
app.kubernetes.io/name: {{ include "lumini-service.name" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
{{- end -}}
