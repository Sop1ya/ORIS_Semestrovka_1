SELECT 'CREATE DATABASE uno_wiki'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'uno_wiki')\gexec
