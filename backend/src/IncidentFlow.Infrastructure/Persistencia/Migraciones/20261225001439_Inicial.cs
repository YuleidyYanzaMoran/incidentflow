using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace IncidentFlow.Infrastructure.Persistencia.Migraciones;

/// <inheritdoc />
public partial class _20261225001439_Inicial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "sistema");

        migrationBuilder.EnsureSchema(
            name: "incidencias");

        migrationBuilder.EnsureSchema(
            name: "seguridad");

        migrationBuilder.EnsureSchema(
            name: "configuracion");

        migrationBuilder.CreateTable(
            name: "auditoria_pendiente",
            schema: "sistema",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                traza_id = table.Column<Guid>(type: "uuid", nullable: true),
                contenido = table.Column<string>(type: "jsonb", nullable: false),
                procesado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                intentos = table.Column<int>(type: "integer", nullable: false),
                ultimo_error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_auditoria_pendiente", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "correos_enviados",
            schema: "sistema",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                destinatario = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_correos_enviados", x => x.id);
                table.CheckConstraint("ck_correos_enviados_estado", "estado IN ('enviado', 'fallido')");
            });

        migrationBuilder.CreateTable(
            name: "intentos_acceso",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                valor = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                intentos = table.Column<int>(type: "integer", nullable: false),
                nivel = table.Column<int>(type: "integer", nullable: false),
                ventana_inicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ultimo_fallo_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                bloqueado_hasta = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_intentos_acceso", x => x.id);
                table.CheckConstraint("ck_intentos_acceso_tipo", "tipo IN ('ip', 'usuario', 'solicitud_ip')");
            });

        migrationBuilder.CreateTable(
            name: "modulos",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                codigo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                padre_id = table.Column<Guid>(type: "uuid", nullable: true),
                posicion = table.Column<int>(type: "integer", nullable: false),
                activo = table.Column<bool>(type: "boolean", nullable: false),
                ambito = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                acciones_aplicables = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_por = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_modulos", x => x.id);
                table.CheckConstraint("ck_modulos_ambito", "ambito IN ('general', 'administrativo', 'superadmin')");
                table.ForeignKey(
                    name: "fk_modulos_modulos_padre_id",
                    column: x => x.padre_id,
                    principalSchema: "seguridad",
                    principalTable: "modulos",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "parametros",
            schema: "configuracion",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clave = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                valor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                minimo = table.Column<int>(type: "integer", nullable: false),
                maximo = table.Column<int>(type: "integer", nullable: false),
                descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                actualizado_por = table.Column<Guid>(type: "uuid", nullable: true),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_por = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_parametros", x => x.id);
                table.CheckConstraint("ck_parametros_tipo", "tipo IN ('entero', 'lista_enteros')");
            });

        migrationBuilder.CreateTable(
            name: "roles",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                codigo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                nombre = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                nivel = table.Column<int>(type: "integer", nullable: false),
                es_administrativo = table.Column<bool>(type: "boolean", nullable: false),
                es_sistema = table.Column<bool>(type: "boolean", nullable: false),
                alcance_incidencias = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_por = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_roles", x => x.id);
                table.CheckConstraint("ck_roles_alcance", "alcance_incidencias IN ('propias', 'todas')");
                table.CheckConstraint("ck_roles_nivel", "nivel BETWEEN 1 AND 99");
            });

        migrationBuilder.CreateTable(
            name: "rol_modulo",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                rol_id = table.Column<Guid>(type: "uuid", nullable: false),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_por = table.Column<Guid>(type: "uuid", nullable: true),
                modulo_id = table.Column<Guid>(type: "uuid", nullable: false),
                lectura = table.Column<bool>(type: "boolean", nullable: false),
                escritura = table.Column<bool>(type: "boolean", nullable: false),
                actualizacion = table.Column<bool>(type: "boolean", nullable: false),
                eliminacion = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_rol_modulo", x => x.id);
                table.ForeignKey(
                    name: "fk_rol_modulo_modulos_modulo_id",
                    column: x => x.modulo_id,
                    principalSchema: "seguridad",
                    principalTable: "modulos",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_rol_modulo_roles_rol_id",
                    column: x => x.rol_id,
                    principalSchema: "seguridad",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "usuarios",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                correo = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                hash_contrasena = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                rol_id = table.Column<Guid>(type: "uuid", nullable: false),
                activo = table.Column<bool>(type: "boolean", nullable: false),
                debe_cambiar_clave = table.Column<bool>(type: "boolean", nullable: false),
                clave_temporal_expira = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_por = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_usuarios", x => x.id);
                table.CheckConstraint("ck_usuarios_correo", "correo = lower(correo)");
                table.ForeignKey(
                    name: "fk_usuarios_roles_rol_id",
                    column: x => x.rol_id,
                    principalSchema: "seguridad",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "incidencias",
            schema: "incidencias",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                numero = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                descripcion = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                prioridad = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                creador_id = table.Column<Guid>(type: "uuid", nullable: false),
                responsable_id = table.Column<Guid>(type: "uuid", nullable: true),
                fecha_resolucion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                fecha_registro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_por = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_incidencias", x => x.id);
                table.CheckConstraint("ck_incidencias_estado", "estado IN ('pendiente', 'en_proceso', 'resuelta', 'cerrada')");
                table.CheckConstraint("ck_incidencias_fecha_resolucion", "fecha_resolucion >= fecha_registro");
                table.CheckConstraint("ck_incidencias_prioridad", "prioridad IN ('baja', 'media', 'alta', 'critica')");
                table.CheckConstraint("ck_incidencias_resolucion_estado", "(fecha_resolucion IS NOT NULL) = (estado IN ('resuelta', 'cerrada'))");
                table.CheckConstraint("ck_incidencias_titulo", "btrim(titulo) <> ''");
                table.ForeignKey(
                    name: "fk_incidencias_usuarios_creador_id",
                    column: x => x.creador_id,
                    principalSchema: "seguridad",
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_incidencias_usuarios_responsable_id",
                    column: x => x.responsable_id,
                    principalSchema: "seguridad",
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "recuperaciones_clave",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                hash_codigo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                expira_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                intentos = table.Column<int>(type: "integer", nullable: false),
                usada_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                anulada_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                agente_usuario = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_recuperaciones_clave", x => x.id);
                table.ForeignKey(
                    name: "fk_recuperaciones_clave_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalSchema: "seguridad",
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "sesiones",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                dispositivo_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                dispositivo_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                agente_usuario = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ultimo_uso = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expira_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                revocada_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                motivo_revocacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_sesiones", x => x.id);
                table.ForeignKey(
                    name: "fk_sesiones_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalSchema: "seguridad",
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "usuario_modulo",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eliminado_por = table.Column<Guid>(type: "uuid", nullable: true),
                modulo_id = table.Column<Guid>(type: "uuid", nullable: false),
                lectura = table.Column<bool>(type: "boolean", nullable: false),
                escritura = table.Column<bool>(type: "boolean", nullable: false),
                actualizacion = table.Column<bool>(type: "boolean", nullable: false),
                eliminacion = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_usuario_modulo", x => x.id);
                table.ForeignKey(
                    name: "fk_usuario_modulo_modulos_modulo_id",
                    column: x => x.modulo_id,
                    principalSchema: "seguridad",
                    principalTable: "modulos",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_usuario_modulo_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalSchema: "seguridad",
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "historial_cambios",
            schema: "incidencias",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                incidencia_id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                accion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                campo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                valor_anterior = table.Column<string>(type: "text", nullable: true),
                valor_nuevo = table.Column<string>(type: "text", nullable: true),
                fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_historial_cambios", x => x.id);
                table.CheckConstraint("ck_historial_cambios_accion", "accion IN ('creacion', 'actualizacion', 'asignacion', 'cambio_estado', 'eliminacion')");
                table.ForeignKey(
                    name: "fk_historial_cambios_incidencias_incidencia_id",
                    column: x => x.incidencia_id,
                    principalSchema: "incidencias",
                    principalTable: "incidencias",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_historial_cambios_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalSchema: "seguridad",
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "tokens_refresco",
            schema: "seguridad",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                sesion_id = table.Column<Guid>(type: "uuid", nullable: false),
                hash_token = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                expira_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                usado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                reemplazado_por_id = table.Column<Guid>(type: "uuid", nullable: true),
                fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tokens_refresco", x => x.id);
                table.ForeignKey(
                    name: "fk_tokens_refresco_sesiones_sesion_id",
                    column: x => x.sesion_id,
                    principalSchema: "seguridad",
                    principalTable: "sesiones",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_tokens_refresco_tokens_refresco_reemplazado_por_id",
                    column: x => x.reemplazado_por_id,
                    principalSchema: "seguridad",
                    principalTable: "tokens_refresco",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_auditoria_pendiente_fecha_creacion",
            schema: "sistema",
            table: "auditoria_pendiente",
            column: "fecha_creacion",
            filter: "procesado_en IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_correos_enviados_fecha_creacion",
            schema: "sistema",
            table: "correos_enviados",
            column: "fecha_creacion");

        migrationBuilder.CreateIndex(
            name: "ix_historial_cambios_incidencia_id_fecha",
            schema: "incidencias",
            table: "historial_cambios",
            columns: new[] { "incidencia_id", "fecha" });

        migrationBuilder.CreateIndex(
            name: "ix_historial_cambios_usuario_id",
            schema: "incidencias",
            table: "historial_cambios",
            column: "usuario_id");

        migrationBuilder.CreateIndex(
            name: "ix_incidencias_creador_id_fecha_registro",
            schema: "incidencias",
            table: "incidencias",
            columns: new[] { "creador_id", "fecha_registro" });

        migrationBuilder.CreateIndex(
            name: "ix_incidencias_estado_fecha_registro",
            schema: "incidencias",
            table: "incidencias",
            columns: new[] { "estado", "fecha_registro" });

        migrationBuilder.CreateIndex(
            name: "ix_incidencias_fecha_registro",
            schema: "incidencias",
            table: "incidencias",
            column: "fecha_registro");

        migrationBuilder.CreateIndex(
            name: "ix_incidencias_numero",
            schema: "incidencias",
            table: "incidencias",
            column: "numero",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_incidencias_prioridad_fecha_registro",
            schema: "incidencias",
            table: "incidencias",
            columns: new[] { "prioridad", "fecha_registro" });

        migrationBuilder.CreateIndex(
            name: "ix_incidencias_responsable_id_fecha_registro",
            schema: "incidencias",
            table: "incidencias",
            columns: new[] { "responsable_id", "fecha_registro" });

        migrationBuilder.CreateIndex(
            name: "ix_intentos_acceso_tipo_valor",
            schema: "seguridad",
            table: "intentos_acceso",
            columns: new[] { "tipo", "valor" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_modulos_codigo",
            schema: "seguridad",
            table: "modulos",
            column: "codigo",
            unique: true,
            filter: "eliminado_en IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_modulos_padre_id",
            schema: "seguridad",
            table: "modulos",
            column: "padre_id");

        migrationBuilder.CreateIndex(
            name: "ix_parametros_clave",
            schema: "configuracion",
            table: "parametros",
            column: "clave",
            unique: true,
            filter: "eliminado_en IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_recuperaciones_clave_usuario_id_fecha_creacion",
            schema: "seguridad",
            table: "recuperaciones_clave",
            columns: new[] { "usuario_id", "fecha_creacion" });

        migrationBuilder.CreateIndex(
            name: "ix_rol_modulo_modulo_id",
            schema: "seguridad",
            table: "rol_modulo",
            column: "modulo_id");

        migrationBuilder.CreateIndex(
            name: "ix_rol_modulo_rol_id_modulo_id",
            schema: "seguridad",
            table: "rol_modulo",
            columns: new[] { "rol_id", "modulo_id" },
            unique: true,
            filter: "eliminado_en IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_roles_codigo",
            schema: "seguridad",
            table: "roles",
            column: "codigo",
            unique: true,
            filter: "eliminado_en IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_sesiones_usuario_id_expira_en",
            schema: "seguridad",
            table: "sesiones",
            columns: new[] { "usuario_id", "expira_en" },
            filter: "revocada_en IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_tokens_refresco_hash_token",
            schema: "seguridad",
            table: "tokens_refresco",
            column: "hash_token",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_tokens_refresco_reemplazado_por_id",
            schema: "seguridad",
            table: "tokens_refresco",
            column: "reemplazado_por_id");

        migrationBuilder.CreateIndex(
            name: "ix_tokens_refresco_sesion_id",
            schema: "seguridad",
            table: "tokens_refresco",
            column: "sesion_id");

        migrationBuilder.CreateIndex(
            name: "ix_usuario_modulo_modulo_id",
            schema: "seguridad",
            table: "usuario_modulo",
            column: "modulo_id");

        migrationBuilder.CreateIndex(
            name: "ix_usuario_modulo_usuario_id_modulo_id",
            schema: "seguridad",
            table: "usuario_modulo",
            columns: new[] { "usuario_id", "modulo_id" },
            unique: true,
            filter: "eliminado_en IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_usuarios_correo",
            schema: "seguridad",
            table: "usuarios",
            column: "correo",
            unique: true,
            filter: "eliminado_en IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_usuarios_rol_id",
            schema: "seguridad",
            table: "usuarios",
            column: "rol_id");

        // La aplicación no usa "public": nadie más debe poder crear objetos allí.
        migrationBuilder.Sql("REVOKE ALL ON SCHEMA public FROM PUBLIC;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "auditoria_pendiente",
            schema: "sistema");

        migrationBuilder.DropTable(
            name: "correos_enviados",
            schema: "sistema");

        migrationBuilder.DropTable(
            name: "historial_cambios",
            schema: "incidencias");

        migrationBuilder.DropTable(
            name: "intentos_acceso",
            schema: "seguridad");

        migrationBuilder.DropTable(
            name: "parametros",
            schema: "configuracion");

        migrationBuilder.DropTable(
            name: "recuperaciones_clave",
            schema: "seguridad");

        migrationBuilder.DropTable(
            name: "rol_modulo",
            schema: "seguridad");

        migrationBuilder.DropTable(
            name: "tokens_refresco",
            schema: "seguridad");

        migrationBuilder.DropTable(
            name: "usuario_modulo",
            schema: "seguridad");

        migrationBuilder.DropTable(
            name: "incidencias",
            schema: "incidencias");

        migrationBuilder.DropTable(
            name: "sesiones",
            schema: "seguridad");

        migrationBuilder.DropTable(
            name: "modulos",
            schema: "seguridad");

        migrationBuilder.DropTable(
            name: "usuarios",
            schema: "seguridad");

        migrationBuilder.DropTable(
            name: "roles",
            schema: "seguridad");
    }
}
