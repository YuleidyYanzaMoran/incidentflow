using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IncidentFlow.Infrastructure.Auditoria.Migraciones;

/// <inheritdoc />
public partial class _20261225001443_Inicial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "auditoria");

        migrationBuilder.CreateTable(
            name: "cambios",
            schema: "auditoria",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                traza_id = table.Column<Guid>(type: "uuid", nullable: true),
                esquema = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                tabla = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                registro_id = table.Column<Guid>(type: "uuid", nullable: false),
                accion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                valores_antes = table.Column<string>(type: "jsonb", nullable: true),
                valores_despues = table.Column<string>(type: "jsonb", nullable: true),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                correo = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_cambios", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "eventos",
            schema: "auditoria",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                traza_id = table.Column<Guid>(type: "uuid", nullable: true),
                categoria = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                nivel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                mensaje = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                detalle = table.Column<string>(type: "text", nullable: true),
                metodo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                ruta = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                codigo_estado = table.Column<int>(type: "integer", nullable: true),
                duracion_ms = table.Column<long>(type: "bigint", nullable: true),
                cuerpo_peticion = table.Column<string>(type: "text", nullable: true),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                correo = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_eventos", x => x.id);
                table.CheckConstraint("ck_eventos_categoria", "categoria IN ('peticion', 'acceso', 'consulta', 'error')");
                table.CheckConstraint("ck_eventos_nivel", "nivel IN ('info', 'advertencia', 'error')");
            });

        migrationBuilder.CreateIndex(
            name: "ix_cambios_fecha",
            schema: "auditoria",
            table: "cambios",
            column: "fecha");

        migrationBuilder.CreateIndex(
            name: "ix_cambios_tabla_registro_id_fecha",
            schema: "auditoria",
            table: "cambios",
            columns: new[] { "tabla", "registro_id", "fecha" });

        migrationBuilder.CreateIndex(
            name: "ix_cambios_traza_id",
            schema: "auditoria",
            table: "cambios",
            column: "traza_id");

        migrationBuilder.CreateIndex(
            name: "ix_cambios_usuario_id_fecha",
            schema: "auditoria",
            table: "cambios",
            columns: new[] { "usuario_id", "fecha" });

        migrationBuilder.CreateIndex(
            name: "ix_eventos_categoria_nivel_fecha",
            schema: "auditoria",
            table: "eventos",
            columns: new[] { "categoria", "nivel", "fecha" });

        migrationBuilder.CreateIndex(
            name: "ix_eventos_fecha",
            schema: "auditoria",
            table: "eventos",
            column: "fecha");

        migrationBuilder.CreateIndex(
            name: "ix_eventos_traza_id",
            schema: "auditoria",
            table: "eventos",
            column: "traza_id");

        migrationBuilder.CreateIndex(
            name: "ix_eventos_usuario_id_fecha",
            schema: "auditoria",
            table: "eventos",
            columns: new[] { "usuario_id", "fecha" });

        // La aplicación no usa "public": nadie más debe poder crear objetos allí.
        migrationBuilder.Sql("REVOKE ALL ON SCHEMA public FROM PUBLIC;");

        // La auditoría solo admite inserciones, también para quien se conecte directamente a la base.
        migrationBuilder.Sql("""
            CREATE FUNCTION auditoria.rechazar_cambio() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'La auditoría es inmutable: % no está permitido en %.', TG_OP, TG_TABLE_NAME;
            END;
            $$;
            CREATE TRIGGER cambios_inmutable BEFORE UPDATE OR DELETE OR TRUNCATE ON auditoria.cambios
                FOR EACH STATEMENT EXECUTE FUNCTION auditoria.rechazar_cambio();
            CREATE TRIGGER eventos_inmutable BEFORE UPDATE OR DELETE OR TRUNCATE ON auditoria.eventos
                FOR EACH STATEMENT EXECUTE FUNCTION auditoria.rechazar_cambio();
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP FUNCTION auditoria.rechazar_cambio() CASCADE;");

        migrationBuilder.DropTable(
            name: "cambios",
            schema: "auditoria");

        migrationBuilder.DropTable(
            name: "eventos",
            schema: "auditoria");
    }
}
