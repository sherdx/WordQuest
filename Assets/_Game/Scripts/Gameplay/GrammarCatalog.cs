using System;
using System.Collections.Generic;

namespace WordQuest.Meadow
{
    public sealed class GrammarGame
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public string Icon { get; }
        public IReadOnlyList<ArticleLevel> Levels { get; }

        internal GrammarGame(string id, string title, string description, string icon, params ArticleLevel[] levels)
        {
            Id = id;
            Title = title;
            Description = description;
            Icon = icon;
            Levels = Array.AsReadOnly(levels);
        }
    }

    public static class GrammarCatalog
    {
        public static IReadOnlyList<GrammarGame> Games { get; } = Array.AsReadOnly(new[]
        {
            new GrammarGame("articles", "A & An", "Choose by the first sound.", "A / An",
                ArticleVocabulary.GetLevel(1), ArticleVocabulary.GetLevel(2), ArticleVocabulary.GetLevel(3)),
            new GrammarGame("nouns", "Singular & Plural", "Tell one from more than one.", "1 / 2",
                L("Regular plurals", "Tell one from more than one.", 1f,
                    new[] { Article.Singular, Article.Plural },
                    new[]
                    {
                        P("Cat", Article.Singular),
                        P("Cats", Article.Plural),
                        P("Dog", Article.Singular),
                        P("Dogs", Article.Plural),
                        P("Book", Article.Singular),
                        P("Books", Article.Plural),
                        P("Car", Article.Singular),
                        P("Cars", Article.Plural)
                    },
                    new[]
                    {
                        P("Apple", Article.Singular),
                        P("Apples", Article.Plural),
                        P("Chair", Article.Singular),
                        P("Chairs", Article.Plural)
                    }),
                L("Plurals with -es", "Tell one from more than one.", 1.2f,
                    new[] { Article.Singular, Article.Plural },
                    new[]
                    {
                        P("Box", Article.Singular),
                        P("Boxes", Article.Plural),
                        P("Bus", Article.Singular),
                        P("Buses", Article.Plural),
                        P("Dish", Article.Singular),
                        P("Dishes", Article.Plural),
                        P("Watch", Article.Singular),
                        P("Watches", Article.Plural),
                        P("Brush", Article.Singular),
                        P("Brushes", Article.Plural)
                    },
                    new[]
                    {
                        P("Class", Article.Singular),
                        P("Classes", Article.Plural),
                        P("Fox", Article.Singular),
                        P("Foxes", Article.Plural)
                    }),
                L("Irregular plurals", "Tell one from more than one.", 1.5f,
                    new[] { Article.Singular, Article.Plural },
                    new[]
                    {
                        P("Child", Article.Singular),
                        P("Children", Article.Plural),
                        P("Man", Article.Singular),
                        P("Men", Article.Plural),
                        P("Woman", Article.Singular),
                        P("Women", Article.Plural),
                        P("Tooth", Article.Singular),
                        P("Teeth", Article.Plural),
                        P("Foot", Article.Singular),
                        P("Feet", Article.Plural)
                    },
                    new[]
                    {
                        P("Person", Article.Singular),
                        P("People", Article.Plural),
                        P("Mouse", Article.Singular),
                        P("Mice", Article.Plural)
                    })),
            new GrammarGame("pronouns", "Pronouns", "Choose who the words refer to.", "He / She",
                L("He and She", "Choose who the words refer to.", 1f,
                    new[] { Article.He, Article.She },
                    new[]
                    {
                        P("A boy", Article.He),
                        P("A girl", Article.She),
                        P("A man", Article.He),
                        P("A woman", Article.She),
                        P("A father", Article.He),
                        P("A mother", Article.She),
                        P("A brother", Article.He),
                        P("A sister", Article.She)
                    },
                    new[]
                    {
                        P("A mother", Article.She),
                        P("A father", Article.He)
                    }),
                L("It and They", "Choose who the words refer to.", 1.2f,
                    new[] { Article.It, Article.They },
                    new[]
                    {
                        P("A cat", Article.It),
                        P("A ball", Article.It),
                        P("A school bag", Article.It),
                        P("A tree", Article.It),
                        P("Two cats", Article.They),
                        P("Three balls", Article.They),
                        P("Two bags", Article.They),
                        P("The children", Article.They)
                    },
                    new[]
                    {
                        P("A bird", Article.It),
                        P("Two dogs", Article.They)
                    }),
                L("I, You, We and They", "Choose who the words refer to.", 1.5f,
                    new[] { Article.I, Article.You, Article.We, Article.They },
                    new[]
                    {
                        P("The person speaking about themselves", Article.I, "The speaker"),
                        P("The person the speaker is talking to", Article.You, "The listener"),
                        P("The person speaking and their friend", Article.We, "Speaker + friend"),
                        P("The speaker points at a group of children.", Article.They, "Those children"),
                        P("My friend and I", Article.We),
                        P("The students", Article.They),
                        P("I am talking to you and your brother.", Article.You, "You + brother"),
                        P("My family and I", Article.We),
                        P("The boys", Article.They),
                        P("The teacher is speaking about herself.", Article.I, "The speaker"),
                        P("The person I am talking to", Article.You, "The listener"),
                        P("My classmates and I", Article.We)
                    },
                    new[]
                    {
                        P("My sister and I", Article.We),
                        P("The player being addressed", Article.You, "The listener")
                    })),
            new GrammarGame("places", "Prepositions of Place", "Describe where things are.", "In / On",
                L("In and On", "Describe where things are.", 1f,
                    new[] { Article.In, Article.On },
                    new[]
                    {
                        P("The apple is ___ the box.\nClue: inside the container.", Article.In, "Apple + box"),
                        P("The book is ___ the table.\nClue: resting on its top.", Article.On, "Book + table"),
                        P("The toys are ___ the bag.\nClue: inside the container.", Article.In, "Toys + bag"),
                        P("The cup is ___ the desk.\nClue: resting on the top.", Article.On, "Cup + desk"),
                        P("The fish is ___ the bowl.\nClue: inside the bowl.", Article.In, "Fish + bowl"),
                        P("The plate is ___ the table.\nClue: resting on the table top.", Article.On, "Plate + table"),
                        P("The pencil is ___ the pencil case.\nClue: inside the case.", Article.In, "Pencil + case"),
                        P("The phone is ___ the chair.\nClue: resting on the seat.", Article.On, "Phone + chair")
                    },
                    new[]
                    {
                        P("The ball is ___ the box.\nClue: completely inside the container.", Article.In, "Ball + box")
                    }),
                L("Under and Behind", "Describe where things are.", 1.2f,
                    new[] { Article.Under, Article.Behind },
                    new[]
                    {
                        P("The cat is ___ the table.\nClue: below the table top.", Article.Under, "Cat + table"),
                        P("The boy is ___ the door.\nClue: at the back of the door.", Article.Behind, "Boy + door"),
                        P("The shoes are ___ the bed.\nClue: below the bed.", Article.Under, "Shoes + bed"),
                        P("The tree is ___ the house.\nClue: at the back of the house.", Article.Behind, "Tree + house"),
                        P("The ball is ___ the chair.\nClue: below the seat.", Article.Under, "Ball + chair"),
                        P("The girl is ___ the tree.\nClue: hidden at the back of the tree.", Article.Behind, "Girl + tree"),
                        P("The bag is ___ the desk.\nClue: below the desk top.", Article.Under, "Bag + desk"),
                        P("The car is ___ the building.\nClue: at the back of the building.", Article.Behind, "Car + building")
                    },
                    new[]
                    {
                        P("The shoes are ___ the bed.\nClue: below the bed frame.", Article.Under, "Shoes + bed"),
                        P("The boy is ___ the tree.\nClue: hidden at the back of it.", Article.Behind, "Boy + tree")
                    }),
                L("Position challenge", "Describe where things are.", 1.5f,
                    new[] { Article.NextTo, Article.Between, Article.InFrontOf },
                    new[]
                    {
                        P("The school is ___ the park and the library.\nClue: the park is to one side and the library to the other.", Article.Between, "School + park"),
                        P("The chair is ___ the desk.\nClue: side by side with the desk.", Article.NextTo, "Chair + desk"),
                        P("The bus is ___ the school.\nClue: at the main entrance, facing away from the school.", Article.InFrontOf, "Bus + school"),
                        P("The cat is ___ the dog and the chair.\nClue: the dog is on one side and the chair is on the other.", Article.Between, "Cat + dog"),
                        P("The lamp is ___ the bed.\nClue: side by side with the bed.", Article.NextTo, "Lamp + bed"),
                        P("The teacher is ___ the class.\nClue: facing the students from the board.", Article.InFrontOf, "Teacher + class"),
                        P("The shop is ___ the bank and the café.\nClue: the bank is on one side and the café on the other.", Article.Between, "Shop + bank"),
                        P("The pencil is ___ the book.\nClue: side by side with the book.", Article.NextTo, "Pencil + book"),
                        P("The car is ___ the house.\nClue: at the entrance side of the house.", Article.InFrontOf, "Car + house")
                    },
                    new[]
                    {
                        P("The lamp is ___ the sofa.\nClue: they are side by side.", Article.NextTo, "Lamp + sofa"),
                        P("The shop is ___ two buildings.\nClue: one building on each side.", Article.Between, "Shop + buildings"),
                        P("The car is ___ the house.\nClue: it is on the entrance side.", Article.InFrontOf, "Car + house")
                    })),
            new GrammarGame("verb-to-be", "Verb to Be", "Complete sentences with am, is or are.", "Am / Is",
                L("Am and Is", "Complete sentences with am, is or are.", 1f,
                    new[] { Article.Am, Article.Is },
                    new[]
                    {
                        P("I ___ happy.", Article.Am, "I ___"),
                        P("He ___ tall.", Article.Is, "He ___"),
                        P("She ___ a teacher.", Article.Is, "She ___"),
                        P("It ___ a cat.", Article.Is, "It ___"),
                        P("I ___ a student.", Article.Am, "I ___"),
                        P("The dog ___ small.", Article.Is, "The dog ___"),
                        P("My mother ___ kind.", Article.Is, "My mother ___"),
                        P("The apple ___ red.", Article.Is, "The apple ___")
                    },
                    new[]
                    {
                        P("I ___ excited.", Article.Am, "I ___"),
                        P("The rabbit ___ white.", Article.Is, "The rabbit ___"),
                        P("My sister ___ seven.", Article.Is, "My sister ___")
                    }),
                L("Is and Are", "Complete sentences with am, is or are.", 1.2f,
                    new[] { Article.Is, Article.Are },
                    new[]
                    {
                        P("They ___ happy.", Article.Are, "They ___"),
                        P("The boys ___ at school.", Article.Are, "The boys ___"),
                        P("The book ___ new.", Article.Is, "The book ___"),
                        P("We ___ friends.", Article.Are, "We ___"),
                        P("The flowers ___ beautiful.", Article.Are, "The flowers ___"),
                        P("My father ___ at home.", Article.Is, "My father ___"),
                        P("The cats ___ hungry.", Article.Are, "The cats ___"),
                        P("The chair ___ blue.", Article.Is, "The chair ___"),
                        P("You ___ kind.", Article.Are, "You ___"),
                        P("The children ___ ready.", Article.Are, "The children ___")
                    },
                    new[]
                    {
                        P("The rabbit ___ white.", Article.Is, "The rabbit ___"),
                        P("We ___ classmates.", Article.Are, "We ___"),
                        P("The pencils ___ on the desk.", Article.Are, "The pencils ___")
                    }),
                L("Am, Is and Are", "Complete sentences with am, is or are.", 1.5f,
                    new[] { Article.Am, Article.Is, Article.Are },
                    new[]
                    {
                        P("I ___ eleven years old.", Article.Am, "I ___"),
                        P("She ___ reading a book.", Article.Is, "She ___"),
                        P("They ___ playing football.", Article.Are, "They ___"),
                        P("We ___ in the classroom.", Article.Are, "We ___"),
                        P("He ___ my best friend.", Article.Is, "He ___"),
                        P("You ___ very helpful.", Article.Are, "You ___"),
                        P("The baby ___ sleeping.", Article.Is, "The baby ___"),
                        P("My parents ___ at work.", Article.Are, "My parents ___"),
                        P("It ___ cold today.", Article.Is, "It ___"),
                        P("I ___ ready for the game.", Article.Am, "I ___"),
                        P("The birds ___ in the tree.", Article.Are, "The birds ___"),
                        P("My teacher ___ nice.", Article.Is, "My teacher ___")
                    },
                    new[]
                    {
                        P("I ___ excited.", Article.Am, "I ___"),
                        P("The rabbit ___ white.", Article.Is, "The rabbit ___"),
                        P("You ___ a good player.", Article.Are, "You ___"),
                        P("My sister ___ seven.", Article.Is, "My sister ___")
                    }))
        });

        private static ArticleLevel L(string title, string cue, float speed, Article[] options,
            ArticleVocabularyEntry[] prompts, ArticleVocabularyEntry[] penalties) =>
            new ArticleLevel(title, cue, speed, options, prompts, penalties);

        private static ArticleVocabularyEntry P(string prompt, Article answer, string card = null) =>
            new ArticleVocabularyEntry(prompt, answer, null, card);

        public static string Label(Article answer)
        {
            switch (answer)
            {
                case Article.NextTo: return "Next to";
                case Article.InFrontOf: return "In front of";
                default: return answer.ToString();
            }
        }
    }
}
