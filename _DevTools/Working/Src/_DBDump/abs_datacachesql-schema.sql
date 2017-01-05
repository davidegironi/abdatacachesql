-- DATABASE

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'abs_datacachesql')
BEGIN
CREATE DATABASE [abs_datacachesql] ON  PRIMARY 
( NAME = N'tst_abdatacachesql', FILENAME = N'C:\Program Files\Microsoft SQL Server\MSSQL10_50.MSSQLSERVER\MSSQL\DATA\abs_datacachesql.mdf' , SIZE = 3072KB , MAXSIZE = UNLIMITED, FILEGROWTH = 1024KB )
 LOG ON 
( NAME = N'tst_abdatacachesql_log', FILENAME = N'C:\Program Files\Microsoft SQL Server\MSSQL10_50.MSSQLSERVER\MSSQL\DATA\abs_datacachesql_log.ldf' , SIZE = 1024KB , MAXSIZE = 2048GB , FILEGROWTH = 10%)
 COLLATE Latin1_General_CI_AS
END;
ALTER DATABASE [abs_datacachesql] SET COMPATIBILITY_LEVEL = 100;
IF (1 = FULLTEXTSERVICEPROPERTY('IsFullTextInstalled'))
begin
EXEC [abs_datacachesql].[dbo].[sp_fulltext_database] @action = 'enable'
end;
ALTER DATABASE [abs_datacachesql] SET ANSI_NULL_DEFAULT OFF;
ALTER DATABASE [abs_datacachesql] SET ANSI_NULLS OFF;
ALTER DATABASE [abs_datacachesql] SET ANSI_PADDING OFF;
ALTER DATABASE [abs_datacachesql] SET ANSI_WARNINGS OFF;
ALTER DATABASE [abs_datacachesql] SET ARITHABORT OFF;
ALTER DATABASE [abs_datacachesql] SET AUTO_CLOSE OFF;
ALTER DATABASE [abs_datacachesql] SET AUTO_SHRINK OFF;
ALTER DATABASE [abs_datacachesql] SET AUTO_UPDATE_STATISTICS ON;
ALTER DATABASE [abs_datacachesql] SET CURSOR_CLOSE_ON_COMMIT OFF;
ALTER DATABASE [abs_datacachesql] SET CURSOR_DEFAULT  GLOBAL;
ALTER DATABASE [abs_datacachesql] SET CONCAT_NULL_YIELDS_NULL OFF;
ALTER DATABASE [abs_datacachesql] SET NUMERIC_ROUNDABORT OFF;
ALTER DATABASE [abs_datacachesql] SET QUOTED_IDENTIFIER OFF;
ALTER DATABASE [abs_datacachesql] SET RECURSIVE_TRIGGERS OFF;
ALTER DATABASE [abs_datacachesql] SET  DISABLE_BROKER;
ALTER DATABASE [abs_datacachesql] SET AUTO_UPDATE_STATISTICS_ASYNC OFF;
ALTER DATABASE [abs_datacachesql] SET DATE_CORRELATION_OPTIMIZATION OFF;
ALTER DATABASE [abs_datacachesql] SET TRUSTWORTHY OFF;
ALTER DATABASE [abs_datacachesql] SET ALLOW_SNAPSHOT_ISOLATION OFF;
ALTER DATABASE [abs_datacachesql] SET PARAMETERIZATION SIMPLE;
ALTER DATABASE [abs_datacachesql] SET READ_COMMITTED_SNAPSHOT OFF;
ALTER DATABASE [abs_datacachesql] SET HONOR_BROKER_PRIORITY OFF;
ALTER DATABASE [abs_datacachesql] SET RECOVERY FULL;
ALTER DATABASE [abs_datacachesql] SET  MULTI_USER;
ALTER DATABASE [abs_datacachesql] SET PAGE_VERIFY CHECKSUM;
ALTER DATABASE [abs_datacachesql] SET DB_CHAINING OFF;
ALTER AUTHORIZATION ON DATABASE::[abs_datacachesql] TO [sa];
ALTER DATABASE [abs_datacachesql] SET  READ_WRITE;
USE abs_datacachesql;
-- TABLES

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[cac_datacaches]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[cac_datacaches](
	[datacaches_id] [int] IDENTITY(1,1) NOT NULL,
	[datacaches_key] [varchar](256) COLLATE Latin1_General_CI_AS NOT NULL,
	[datacaches_value] [varchar](4096) COLLATE Latin1_General_CI_AS NOT NULL,
	[datacaches_datetime] [datetime] NOT NULL,
	[datacaches_expires] [datetime] NULL,
 CONSTRAINT [PK_cac_datacaches] PRIMARY KEY CLUSTERED 
(
	[datacaches_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END;
ALTER AUTHORIZATION ON [dbo].[cac_datacaches] TO  SCHEMA OWNER;
SET ANSI_PADDING ON;
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[cac_datacaches]') AND name = N'UX_datacaches_key')
CREATE UNIQUE NONCLUSTERED INDEX [UX_datacaches_key] ON [dbo].[cac_datacaches]
(
	[datacaches_key] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY];
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_cac_datacaches_cac_datacaches]') AND parent_object_id = OBJECT_ID(N'[dbo].[cac_datacaches]'))
ALTER TABLE [dbo].[cac_datacaches]  WITH CHECK ADD  CONSTRAINT [FK_cac_datacaches_cac_datacaches] FOREIGN KEY([datacaches_id])
REFERENCES [dbo].[cac_datacaches] ([datacaches_id]);
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_cac_datacaches_cac_datacaches]') AND parent_object_id = OBJECT_ID(N'[dbo].[cac_datacaches]'))
ALTER TABLE [dbo].[cac_datacaches] CHECK CONSTRAINT [FK_cac_datacaches_cac_datacaches];
